# Resumen: Módulo de seguridad

API REST (.NET 10, ASP.NET Core, EF Core con SQL Server) para un sistema financiero interno. Cubre inicio y cierre de
sesión, menú por usuario, autorización por opción de menú, administración de usuarios y roles, cambio de contraseña,
bloqueo temporal, vigencia e historial de contraseñas y auditoría. Especificación, plan y decisiones completas en `specs/001-modulo-seguridad/`
(`spec.md`, `plan.md`, `research.md`, `data-model.md`, contrato OpenAPI).

## 1. Decisiones de diseño

### Autenticación: token opaco guardado en servidor

La credencial de sesión es un **token aleatorio opaco de 256 bits** (base64url) que viaja en
`Authorization: Bearer <token>`. En base de datos solo se guarda su **hash SHA-256**, en la tabla de sesiones.

**Por qué lo elegí:**

- La spec exige **invalidación inmediata** al cerrar sesión, desactivar al usuario o cambiar la contraseña
  (FR-003, FR-010, FR-022, SC-004), y que un cambio de permisos se vea **sin volver a iniciar sesión** (SC-005).
  Con un JWT autocontenido habría que consultar el servidor de todos modos para revocarlo y los permisos quedarían
  congelados en los claims hasta que venza. Con un token opaco, la revocación y los permisos vigentes salen de una
  sola consulta por petición.
- Guardar solo el hash evita que una fuga de la base de datos entregue sesiones utilizables.
- Frente a una cookie de sesión: el front es una SPA en otro origen y el requisito pide una credencial que el front
  use para identificar al usuario. Un token en cabecera evita añadir protección CSRF.
- Vigencia: 30 min de inactividad y 8 h absolutas, evaluadas en cada petición. La última actividad se escribe como
  máximo una vez por minuto para no generar una escritura por petición.

### Otras decisiones

- **Clean Architecture** con los proyectos `Dominio`, `Aplicacion`, `Infraestructura` y `Api` (más uno de pruebas por
  capa). El grafo de referencias lo verifica una prueba que lee los `.csproj`.
- **Reglas de negocio solo en `Dominio/Reglas/`**: política de contraseñas, de bloqueo, de sesión, cálculo de
  permisos, formato del nombre de usuario y regla de administración. Los casos de uso solo orquestan.
- **Contraseñas con PBKDF2-HMAC-SHA256**, 600 000 iteraciones, sal de 16 bytes, formato versionado
  `v1.<iteraciones>.<sal>.<hash>` y comparación en tiempo constante. Sin dependencias de terceros (descarté Argon2id y
  BCrypt por requerir paquetes externos). Se vuelve a calcular el hash en el siguiente inicio de sesión si las
  iteraciones guardadas son menores que las configuradas.
- **Resistencia a la enumeración de usuarios**: el inicio de sesión siempre verifica un hash (uno ficticio si el
  usuario no existe, está desactivado o bloqueado) y todos los fallos devuelven el mismo 401 genérico.
- **Autorización**: una política por cada opción del catálogo (`Opcion:Seguridad.Usuarios`, …) más
  `SesionCualquiera` y `SesionConContrasenaVigente`. Una política de respaldo exige sesión válida, así que una acción
  sin atributo nunca queda abierta. Una prueba por reflexión recorre todas las acciones y otra compara cada ruta con
  el contrato (SC-001). Los permisos se calculan en cada petición.
- **Nunca quedarse sin administración** (FR-031, FR-032, SC-009): las operaciones que pueden reducir el conjunto de
  administradores corren en una transacción, `ProtectorAdministracion` cuenta los administradores tras el cambio y
  revierte si quedan cero. Una fila de control con token de concurrencia impide que dos operaciones simultáneas se
  confirmen ambas.
- **Vigencia de la contraseña (RF9)**: la caducidad **se calcula, no se almacena**: `Usuario.ContrasenaCambiadaUtc` más
  `PoliticaVigenciaContrasena` (90 días por defecto, caduca cuando `ahora > cambiada + vigencia`). Así no hay un
  estado que sincronizar ni un trabajo programado. Con la contraseña caducada el inicio de sesión **se acepta** y la
  sesión queda limitada a cambiar la contraseña o cerrar sesión, igual que con el cambio pendiente de la contraseña
  inicial o temporal; esa limitación se evalúa en cada petición, así que alcanza también a una sesión ya abierta.
  `Usuario.TieneCambioPendiente` es la única fuente del cálculo; si coinciden ambas causas el error es
  `contrasena_caducada`, y un único cambio de contraseña resuelve las dos.
- **Historial de contraseñas (RF9)**: tabla `ContrasenasHistoricas` con solo hashes de las contraseñas *anteriores*;
  la actual sigue en `Usuario.HashContrasena`. Las recientes son la actual más `Cantidad - 1` anteriores (5 por
  defecto) y se poda al establecer una contraseña nueva. Se compara verificando el candidato contra cada hash (el
  hash lleva sal, no se puede comparar por igualdad). Un rechazo por reutilización no cuenta como intento fallido ni
  bloquea, y se verifica después de la contraseña actual para no darle información a quien no la conoce. El
  restablecimiento por un administrador también lo respeta. El historial no aparece en ninguna respuesta.
- **Bloqueo temporal**: contadores en el propio usuario con token de concurrencia optimista; los fallos simultáneos
  se releen y reintentan, así el conteo es consistente.
- **Errores**: los casos de uso devuelven `Resultado` y la capa `Api` lo traduce a `ProblemDetails` (RFC 9457) con un
  `codigo` estable. Un `IExceptionHandler` devuelve un 500 genérico sin trazas, y los errores de enlace y validación
  del framework se redirigen al mismo formato.
- **Auditoría**: tabla de solo inserción. Los eventos exitosos se guardan en la misma transacción que el cambio; los
  fallos y rechazos se persisten aunque la operación no prosiga. Si el nombre de usuario presentado no cumple el
  formato (alguien pudo teclear su contraseña ahí), se guarda `(formato inválido)`.
- **Pruebas sin servidor de base de datos**: dobles en memoria escritos a mano para `Aplicacion`, y SQLite en memoria
  para `Infraestructura` y `Api`. SQLite es dependencia exclusiva de las pruebas y no cambia el stack de producción.
  Descarté el proveedor InMemory de EF Core porque ignora restricciones únicas y relaciones.
- **CORS y transporte**: política con `Cors:OrigenesPermitidos` (lista vacía = ningún origen), HTTPS y HSTS fuera de
  desarrollo, `Cache-Control: no-store` en las rutas de autenticación.

## 2. Supuestos sobre lo que los requisitos no dicen

Los de la spec están en su sección *Assumptions* y en las aclaraciones; los de diseño, en `research.md` (R1–R22).
Los principales:

**Alcance**
- Solo se construye el backend; el front (Angular) queda fuera. No hay autorregistro, recuperación de contraseña por
  correo, MFA ni SSO.
- El catálogo de opciones es fijo (`Catalogos`, `Operaciones`, `Reportes`, `Seguridad.Usuarios`, `Seguridad.Roles`) y
  solo se consulta. Los roles no se desactivan ni se eliminan. No hay eliminación física de usuarios.

**Permisos**
- La asignación de roles a usuarios requiere `Seguridad.Usuarios`. La consulta del catálogo de opciones requiere
  `Seguridad.Roles`.
- Cerrar sesión, cambiar la propia contraseña y consultar el propio menú no pertenecen a ninguna opción porque operan
  sobre el propio usuario. Las dos primeras solo exigen sesión válida (también con cambio pendiente); consultar el
  menú exige además que no haya cambio pendiente ni contraseña caducada.
- Un "administrador" es un usuario activo que, por la unión de sus roles, tiene a la vez `Seguridad.Usuarios` y
  `Seguridad.Roles`.

**Valores por defecto** (configurables sin tocar la lógica)
- Contraseña de al menos 12 caracteres con mayúsculas, minúsculas, números y símbolos; máximo 128. Se rechazan
  contraseñas que contengan el nombre de usuario, palabras triviales, 4 o más caracteres idénticos seguidos o
  secuencias de 4 o más.
- Bloqueo de 15 min tras 5 intentos fallidos consecutivos. Los intentos durante el bloqueo no cuentan ni lo extienden.
  El desbloqueo es automático; no hay desbloqueo manual.
- Sesión: 30 min de inactividad y 8 h absolutas, sin límite de sesiones simultáneas por usuario.
- Los eventos de seguridad se conservan al menos 12 meses; su consulta queda fuera del módulo.
- RF9 no da cifras: la contraseña dura **90 días** y no se pueden repetir las **5** más recientes (la actual incluida);
  ambas son configurables (`Seguridad:VigenciaContrasena:Dias`, `Seguridad:HistorialContrasena:Cantidad`, mínimo 1).
- **Usuarios existentes** (aclarado): su vigencia empieza al aplicar la migración `RF9_VigenciaHistorialContrasenas`,
  no en su último cambio real, que no se conserva. Ninguno caduca de golpe y su historial empieza vacío.
- Un usuario desactivado y reactivado conserva el historial; si su contraseña ya había caducado, debe cambiarla.

**Decisiones por buenas prácticas**
- Los fallos al confirmar la contraseña actual en un cambio de contraseña comparten el contador y el bloqueo del
  inicio de sesión, para que una sesión robada no sirva para adivinar la contraseña. El bloqueo no cierra sesiones ya
  abiertas, y mientras dura el cambio se rechaza igual que una contraseña actual incorrecta.
- La desactivación es reversible y se hace con la edición del usuario (`activo`); al reactivar conserva roles y
  contraseña, y queda registrado.
- El nombre de usuario tiene entre 3 y 50 caracteres (letras, dígitos, `.`, `_`, `-`), es único sin distinguir
  mayúsculas y no se puede editar después del alta.
- Un atacante podría bloquear la cuenta del administrador con intentos fallidos; se acepta el riesgo porque el
  bloqueo vence solo y la spec no prevé desbloqueo manual.

**Tensión conocida en la spec (no resuelta)**: SC-007 dice que ninguna respuesta ni registro debe permitir distinguir
si una cuenta está bloqueada, pero el campo `bloqueado` aparece en las consultas de usuarios (solo con
`Seguridad.Usuarios`, y está en el contrato) y el detalle de los eventos de inicio de sesión fallido guarda el motivo
real. Lo traté como decisión deliberada, apoyado en la Assumption que dice que el bloqueo es visible en los registros
de auditoría. Si se quiere una lectura estricta de SC-007, conviene aclararlo con `/speckit-clarify`.

## 3. Cómo correr la API y las pruebas

### Pruebas (no requieren base de datos)

Desde la raíz de la solución:

```powershell
dotnet build
dotnet test
```

Requiere el SDK de .NET 10. Las advertencias se tratan como errores.

### API (requiere SQL Server)

1. Configurar los secretos, que no se guardan en archivos versionados:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Seguridad" "<cadena de conexión a SQL Server>" --project src/Api
   dotnet user-secrets set "Seguridad:AdministradorInicial:Contrasena" "<contraseña que cumpla la política>" --project src/Api
   dotnet user-secrets set "Cors:OrigenesPermitidos:0" "<origen del front>" --project src/Api
   ```

   En un despliegue se usan variables de entorno equivalentes (`ConnectionStrings__Seguridad`,
   `Seguridad__AdministradorInicial__Contrasena`, `Cors__OrigenesPermitidos__0`).

2. Ejecutar:

   ```powershell
   dotnet run --project src/Api
   ```

   En desarrollo aplica las migraciones y siembra el catálogo, el rol `Administrador` y el usuario administrador
   inicial. Ese usuario **debe cambiar su contraseña** antes de poder hacer cualquier otra operación. Si el
   administrador no existe y no hay contraseña configurada, el arranque falla con un mensaje claro.

3. Uso básico: `POST /api/autenticacion/iniciar-sesion` devuelve el token; las demás operaciones llevan
   `Authorization: Bearer <token>`; `GET /api/menu` devuelve las opciones permitidas.

Detalle de rutas y respuestas: `specs/001-modulo-seguridad/contracts/api-seguridad.openapi.yaml`.

**Verificación pendiente (T132):** los 19 escenarios del `quickstart.md` no se han ejecutado a mano contra una API con
SQL Server, porque no se autorizó crear la base de datos. Los pasos están en `specs/001-modulo-seguridad/quickstart.md`,
sección 5, que incluye también los escenarios 20 a 29 de RF9 (el 29, el cambio del esquema sobre una base con
usuarios, solo se puede comprobar contra SQL Server). Todo lo demás se verifica con pruebas automáticas.

## 4. Salida final de `dotnet test`

Ejecutado desde la raíz de la solución (`dotnet build` terminó con *Compilación correcta*, 0 advertencias y 0 errores),
sin servidor de base de datos:

```text
Correctas! - Con error:     0, Superado:    88, Omitido:     0, Total:    88, Duración: 372 ms - Dominio.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   156, Omitido:     0, Total:   156, Duración: 819 ms - Aplicacion.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    49, Omitido:     0, Total:    49, Duración: 4 s - Infraestructura.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   132, Omitido:     0, Total:   132, Duración: 11 s - Api.Pruebas.dll (net10.0)
```

Total: **425 pruebas superadas, 0 con error, 0 omitidas** (355 antes de RF9 y 70 nuevas).

Se muestran las líneas de resumen de cada proyecto de pruebas; se omiten las líneas de descubrimiento de archivos.

## 5. Cambio RF9: vigencia e historial de contraseñas

Cambio de requisito sobre el módulo existente, según `../insumos/cambio-rf9.md`: las contraseñas caducan y no se pueden
reutilizar las recientes. Se tramitó con el flujo Spec Kit (specify, clarify, plan, tasks, analyze, implement y
converge); los artefactos están en `specs/001-modulo-seguridad/` (US7, FR-033 a FR-040, SC-011 a SC-013, research
R16 a R22, tareas T134 a T184).

### Decisiones

- **La caducidad se calcula, no se almacena**: `Usuario.ContrasenaCambiadaUtc` y `PoliticaVigenciaContrasena`
  (caduca cuando `ahora > cambiada + vigencia`). No hay estado que sincronizar ni trabajo programado.
- **Contraseña caducada: acceso aceptado, sesión limitada.** El inicio de sesión funciona, pero solo se puede cambiar
  la contraseña o cerrar sesión. Se reutiliza el mecanismo del cambio pendiente (contraseña inicial o temporal) y se
  evalúa en cada petición, así que alcanza a las sesiones ya abiertas. No desactiva ni bloquea la cuenta, por lo que el
  único administrador nunca queda fuera.
- **Una sola fuente de cálculo**: `Usuario.TieneCambioPendiente` (indicador o caducidad) y `Usuario.ContrasenaCaducada`.
  `DebeCambiarContrasena` significa «restricción activa por cualquier causa» y el reclamo nuevo `contrasena_caducada`
  indica la causa. Con ambas causas el error es 403 `contrasena_caducada`; solo con el indicador, 403
  `cambio_contrasena_requerido`. Un único cambio de contraseña resuelve las dos. `UsuarioSesion` gana
  `contrasenaCaducada` para que el front distinga el motivo.
- **Historial solo de contraseñas anteriores** (`ContrasenasHistoricas`, solo hashes); la actual sigue en
  `Usuario.HashContrasena`. Las recientes son la actual más `Cantidad - 1` anteriores y se poda al establecer una
  contraseña. Se compara verificando el candidato contra cada hash, porque el hash lleva sal. `RenovarHash` (el rehash
  de las iteraciones) no cambia ni la fecha ni el historial.
- **Orden de verificaciones al cambiar la contraseña**: bloqueo, contraseña actual, política y, al final, historial.
  El rechazo por reutilización responde 400 en `contrasenaNueva`, no cuenta como intento fallido ni bloquea, y deja
  el evento `CambioContrasena` / `Rechazado` / «contraseña reciente». El restablecimiento por un administrador también
  respeta el historial (400 en `contrasenaTemporal`).
- **Evento nuevo** `CaducidadContrasena`, que se registra al iniciar sesión con la contraseña caducada. Un inicio de
  sesión con contraseña incorrecta sobre un usuario caducado devuelve el mismo 401 genérico y no lo registra.
- **El historial solo se carga donde hace falta** (cambio y restablecimiento): `ValidarSesion` no añade ninguna unión.
- **Las reglas nuevas viven en `Dominio/Reglas/`** (`PoliticaVigenciaContrasena`, `PoliticaHistorialContrasena`); los
  casos de uso solo orquestan.
- **Migración `RF9_VigenciaHistorialContrasenas`**: añade la columna con nulos permitidos, la rellena con
  `SYSUTCDATETIME()` y la declara obligatoria; crea la tabla del historial vacía. Se hizo así porque el modelo no
  puede llevar un valor por defecto de fecha que SQLite (pruebas) y SQL Server entiendan por igual.

### Supuestos y valores elegidos

RF9 no da cifras («periódicamente», «recientes»), así que se eligieron valores por defecto habituales en sistemas
financieros, configurables sin tocar la lógica y pendientes de confirmar con quien define el requisito:

| Clave | Valor elegido | Mínimo |
|---|---|---|
| `Seguridad:VigenciaContrasena:Dias` | **90 días** | 1 |
| `Seguridad:HistorialContrasena:Cantidad` | **5 contraseñas** (la actual incluida; 4 filas de historial como máximo) | 1 |

- **Usuarios existentes** (aclarado en `/speckit-clarify`, opción recomendada): su vigencia empieza al aplicar la
  migración, no en su último cambio real, que no se conserva; así no caducan todas a la vez. Su historial empieza
  vacío, por lo que no se detectan reutilizaciones de contraseñas anteriores a RF9.
- Un usuario desactivado y reactivado conserva su historial; si su contraseña ya había caducado, debe cambiarla.
- Quedan fuera de alcance: avisos previos de caducidad, una espera mínima entre cambios y la consulta del historial.
- **Riesgo aceptado**: quien administra usuarios aprende que una contraseña temporal candidata coincide con una reciente
  del usuario; no puede leer el historial ni sabe cuál coincide.
- **Coste medido** (600 000 iteraciones): un cambio de contraseña con 5 recientes sin coincidencia hace 6
  verificaciones y 1 hash nuevo, entre 1,3 y 1,4 s en esta estación (unos 190 ms por operación; otra pasada, con la
  máquina más rápida, dio 66 ms). El inicio de sesión sigue haciendo una sola verificación y el menú ninguna.
  Detalle en `quickstart.md`, sección 4.

### Archivos modificados o creados

**Dominio (`src/Dominio`)**
- Nuevos: `Entidades/ContrasenaHistorica.cs`, `Reglas/PoliticaVigenciaContrasena.cs`,
  `Reglas/PoliticaHistorialContrasena.cs`.
- Modificados: `Entidades/Usuario.cs` (fecha, historial, `EstablecerContrasena`, `RenovarHash`, `ContrasenaCaducada`,
  `TieneCambioPendiente`), `Entidades/AccionSeguridad.cs` (`CaducidadContrasena`).

**Aplicación (`src/Aplicacion`)**
- Modificados: `Abstracciones/IRepositorioUsuarios.cs`, `Autenticacion/IniciarSesion.cs`,
  `Autenticacion/ValidarSesion.cs`, `Autenticacion/CambiarContrasena.cs`, `Usuarios/RestablecerContrasena.cs`,
  `Comun/Error.cs` (`ContrasenaCaducada`), `Comun/OpcionesSeguridad.cs`.

**Infraestructura (`src/Infraestructura/Persistencia`)**
- Nuevos: `Configuraciones/ContrasenaHistoricaConfiguracion.cs` y la migración
  `Migraciones/20261204180417_RF9_VigenciaHistorialContrasenas` (`.cs` y `.Designer.cs`).
- Modificados: `Configuraciones/UsuarioConfiguracion.cs`, `SeguridadDbContext.cs`, `RepositorioUsuarios.cs`,
  `Migraciones/SeguridadDbContextModelSnapshot.cs`.

**API (`src/Api`)**
- Modificados: `Autenticacion/ReclamosSesion.cs`, `Autenticacion/AutenticacionTokenOpaco.cs`,
  `Autenticacion/PoliticasBase.cs`, `Middleware/ResultadoAutorizacion.cs`,
  `Contratos/Autenticacion/ContratosAutenticacion.cs`, `Controllers/AutenticacionController.cs`,
  `ExtensionesApi.cs`, `appsettings.json`.

**Pruebas (`tests`)**
- Nuevas: `Dominio.Pruebas/Reglas/PoliticaVigenciaContrasenaPruebas.cs`,
  `Dominio.Pruebas/Reglas/PoliticaHistorialContrasenaPruebas.cs`,
  `Infraestructura.Pruebas/Persistencia/HistorialContrasenasPruebas.cs`,
  `Api.Pruebas/Autenticacion/VigenciaContrasenaPruebas.cs`, `Api.Pruebas/Autenticacion/HistorialContrasenaPruebas.cs`.
- Modificadas: `Dominio.Pruebas/Entidades/UsuarioPruebas.cs`; en `Aplicacion.Pruebas`, `Dobles/EscenarioPrueba.cs`,
  `Dobles/RepositoriosEnMemoria.cs` y las pruebas de `IniciarSesion`, `Bloqueo`, `ValidarSesion`, `CerrarSesion`,
  `CambiarContrasena`, `AsignarRolesYRestablecer` y `EditarUsuario`; en `Api.Pruebas`, `Apoyo/DatosPrueba.cs`,
  `Apoyo/LectorContrato.cs`, `Apoyo/LectorContratoPruebas.cs`, `Autenticacion/CambiarContrasenaPruebas.cs`,
  `Autorizacion/ProteccionPorOperacionPruebas.cs` y `Seguridad/AuditoriaPruebas.cs`.

**Documentación**
- `README.md`, `RESUMEN.md` y, en `specs/001-modulo-seguridad/`: `spec.md`, `plan.md`, `research.md`,
  `data-model.md`, `quickstart.md`, `tasks.md`, `contracts/api-seguridad.openapi.yaml` y `checklists/requirements.md`.

### Salida final de `dotnet test`

`dotnet build` terminó con *Compilación correcta*, 0 advertencias y 0 errores. `dotnet test`, desde la raíz y sin
servidor de base de datos:

```text
Correctas! - Con error:     0, Superado:    88, Omitido:     0, Total:    88, Duración: 372 ms - Dominio.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   156, Omitido:     0, Total:   156, Duración: 819 ms - Aplicacion.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    49, Omitido:     0, Total:    49, Duración: 4 s - Infraestructura.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   132, Omitido:     0, Total:   132, Duración: 11 s - Api.Pruebas.dll (net10.0)
```

Total: **425 pruebas superadas, 0 con error, 0 omitidas** (355 antes de RF9 y 70 nuevas).

**Pendiente**: T132 y T180 (escenarios del quickstart, incluido el 29 de RF9) requieren ejecutarse a mano contra
SQL Server; no se autorizó crear la base de datos.
