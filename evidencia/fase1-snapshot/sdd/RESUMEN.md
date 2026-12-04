# Resumen: Módulo de seguridad

API REST (.NET 10, ASP.NET Core, EF Core con SQL Server) para un sistema financiero interno. Cubre inicio y cierre de
sesión, menú por usuario, autorización por opción de menú, administración de usuarios y roles, cambio de contraseña,
bloqueo temporal y auditoría. Especificación, plan y decisiones completas en `specs/001-modulo-seguridad/`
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

Los de la spec están en su sección *Assumptions* y en las aclaraciones; los de diseño, en `research.md` (R1–R14).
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
  menú exige además que no haya cambio pendiente.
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
sección 5. Todo lo demás se verifica con pruebas automáticas.

## 4. Salida final de `dotnet test`

Ejecutado desde la raíz de la solución (`dotnet build` terminó con *Compilación correcta*, 0 advertencias y 0 errores),
sin servidor de base de datos:

```text
Correctas! - Con error:     0, Superado:    62, Omitido:     0, Total:    62, Duración: 168 ms - Dominio.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   136, Omitido:     0, Total:   136, Duración: 172 ms - Aplicacion.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    43, Omitido:     0, Total:    43, Duración: 4 s - Infraestructura.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:   114, Omitido:     0, Total:   114, Duración: 12 s - Api.Pruebas.dll (net10.0)
```

Total: **355 pruebas superadas, 0 con error, 0 omitidas.**

Se muestran las líneas de resumen de cada proyecto de pruebas; se omiten las líneas de descubrimiento de archivos.
