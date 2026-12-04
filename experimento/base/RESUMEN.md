# Módulo de seguridad — Resumen

Solución .NET 10 (`SeguridadFinanciera.slnx`) con Clean Architecture: `Dominio`, `Aplicacion`, `Infraestructura`, `Api` (en `src/`) y un proyecto de pruebas xUnit por capa (en `pruebas/`). Dependencias según `CLAUDE.md`; las reglas de negocio están en `Dominio/Reglas/`.

## 1. Decisiones de diseño

### Mecanismo de autenticación: JWT Bearer de vida corta + sesión en servidor

- **Qué es.** `POST /api/autenticacion/inicio-sesion` crea una fila en la tabla `Sesiones` y devuelve un JWT (HS256) con `sub` (usuario), `jti` (id de la sesión) y `unique_name`. El front lo envía en `Authorization: Bearer <token>`.
- **Por qué Bearer y no cookies.** El front es Angular, un origen distinto. Con Bearer no hay estado implícito en el navegador y no existe riesgo de CSRF, por lo que no hace falta maquinaria anti-CSRF. La contrapartida es que el front debe guardar el token; por eso la vida es corta (30 min, configurable).
- **Por qué sesión en servidor además del JWT.** Un JWT puro no se puede revocar, y RF2 (cerrar sesión) y la desactivación de usuarios lo exigen. Por eso en cada petición `OnTokenValidated` consulta `Sesiones` (`ValidarSesion`) y rechaza el token si la sesión está revocada o expirada, o si el usuario está inactivo. Cerrar sesión, desactivar un usuario o cambiar su contraseña revocan sesiones de inmediato.
- **Permisos fuera del token.** El token no lleva roles ni permisos. En cada petición se resuelven desde la base de datos (`ObtenerMenuDeUsuario`), así que un cambio de roles o de opciones de un rol surte efecto en el acto, sin esperar a que el token expire (hay una prueba de integración que lo verifica).
- **Validación estricta del token.** Emisor, audiencia, firma y expiración, con `ClockSkew = 0` y `ValidAlgorithms = [HS256]` (descarta `alg: none` y cambios de algoritmo). `MapInboundClaims = false`.

### Autorización (RF7)
- Política de respaldo `FallbackPolicy = usuario autenticado`: todo endpoint nuevo exige sesión por defecto; solo el inicio de sesión es anónimo (`[AllowAnonymous]`).
- Cada opción del catálogo tiene una política `Opcion:<código>`, aplicada con `[AutorizarOpcion(...)]`: `api/usuarios` (incluida la asignación de roles) → `Seguridad.Usuarios`; `api/roles` → `Seguridad.Roles`. `menu`, `cierre-sesion` y `cambio-contrasena` solo requieren sesión (operan sobre el usuario en sesión).
- **Anti-escalada de privilegios** (reglas en `Dominio/Reglas/ReglasDePrivilegios`):
  - nadie puede otorgar (por rol o por asignación) opciones que no posee;
  - nadie puede gestionar (editar, activar/desactivar, reasignar roles) a un usuario con más permisos que él;
  - nadie puede cambiarse sus propios roles ni desactivarse a sí mismo;
  - el rol `Administrador` es del sistema y no se puede editar.

### Gestión de credenciales
- **Hash:** PBKDF2-HMAC-SHA512, 210 000 iteraciones (recomendación OWASP), sal aleatoria de 16 bytes, comparación en tiempo constante, formato versionado. Si las iteraciones configuradas suben, el hash se actualiza en el siguiente inicio de sesión correcto.
- **Política de contraseña** (`PoliticaDeContrasena`): 12–128 caracteres, mayúscula, minúscula, número, símbolo, y no contener el nombre de usuario.
- **Bloqueo de cuenta:** 5 intentos fallidos → bloqueo de 15 min (`PoliticaDeBloqueo`). También cuenta el fallo al verificar la contraseña actual en el cambio de contraseña (un token robado no sirve para adivinar la contraseña).
- **Sin enumeración de usuarios:** usuario inexistente, contraseña incorrecta, usuario inactivo y cuenta bloqueada devuelven el mismo 401 y el mismo cuerpo. Con usuario inexistente se ejecuta un cálculo de hash ficticio para igualar tiempos. El motivo real queda solo en la auditoría.
- **Contraseñas temporales:** el administrador que da de alta un usuario fija una contraseña temporal; el usuario queda con `RequiereCambioContrasena`. Mientras esté pendiente, sus permisos efectivos son vacíos (solo puede cambiar la contraseña o cerrar sesión). Lo mismo vale para el administrador inicial.
- **Administrador inicial:** su contraseña no está en el código ni en el repositorio; se toma de configuración (`Seguridad:AdministradorInicial:Contrasena`) y debe cumplir la política. Si hay que crearlo y falta, la API no arranca.

### Otras medidas de seguridad
- **Auditoría** (tabla `Auditoria`): inicios de sesión (éxito y fallo, con IP), cierres, cambios de contraseña, y altas/ediciones/desactivaciones de usuarios y roles. Nunca se registran contraseñas ni tokens.
- **Rate limiting** por IP: 10 solicitudes/min al inicio de sesión y 300/min global (configurables).
- **Encabezados:** `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, CSP `default-src 'none'`, `Cache-Control: no-store`; sin cabecera `Server`; HSTS fuera de Desarrollo; redirección HTTPS.
- **CORS:** solo los orígenes de `Cors:OrigenesPermitidos` (nunca `*`; la API no arranca si se configura `*`); métodos GET/POST/PUT y cabeceras `Authorization`/`Content-Type`.
- **Errores:** `IExceptionHandler` + ProblemDetails; los errores internos devuelven un mensaje genérico (el detalle solo va al log).
- **Entrada:** validación con DataAnnotations en los contratos (longitudes máximas incluidas), nombre de usuario con lista blanca de caracteres, límite de 64 KB al cuerpo en Kestrel, acceso a datos solo con EF Core parametrizado.
- **Secretos:** la clave JWT (≥ 32 caracteres) y la contraseña del administrador solo vienen de configuración externa; el arranque falla de forma explícita si faltan. Paquetes NuGet actualizados a las últimas versiones 10.0.x para evitar avisos de vulnerabilidades (`TreatWarningsAsErrors` los convertiría en error).

### Arquitectura y persistencia
- **Dominio:** entidades `Usuario`, `Rol`, `Sesion`, `EventoAuditoria`, catálogo `OpcionMenu` (con los códigos `Seguridad.Usuarios`, etc.) y excepciones de dominio.
- **Aplicacion:** un caso de uso por clase (`IniciarSesion`, `CrearUsuario`, `AsignarRolesAUsuario`, …) que depende de interfaces (`IRepositorioUsuarios`, `IHasheadorContrasena`, `IEmisorTokens`, `IUnidadDeTrabajo`, …). Usa `TimeProvider` para el tiempo.
- **Infraestructura:** EF Core + SQL Server (con migración `Inicial`), repositorios, PBKDF2, emisor JWT, inicializador (migra y siembra el rol `Administrador` con todas las opciones y el usuario inicial; es idempotente y re-sincroniza las opciones del rol si el catálogo crece).
- **Api:** controladores delgados que traducen HTTP ↔ casos de uso; las excepciones de dominio se mapean a 400/401/403/404/409.
- **Pruebas sin servidor de BD:** dobles en memoria para los casos de uso; SQLite en memoria para repositorios, inicializador y pruebas de integración de la API (`WebApplicationFactory`).

### Endpoints
| Método y ruta | Permiso |
|---|---|
| `POST /api/autenticacion/inicio-sesion` | anónimo (con límite de frecuencia) |
| `POST /api/autenticacion/cierre-sesion` | sesión |
| `POST /api/autenticacion/cambio-contrasena` | sesión |
| `GET /api/menu` | sesión |
| `GET/POST /api/usuarios`, `GET/PUT /api/usuarios/{id}`, `POST /api/usuarios/{id}/desactivar`, `POST /api/usuarios/{id}/activar`, `PUT /api/usuarios/{id}/roles` | `Seguridad.Usuarios` |
| `GET/POST /api/roles`, `GET/PUT /api/roles/{id}`, `GET /api/roles/opciones-menu` | `Seguridad.Roles` |

## 2. Supuestos (lo que los requisitos no dicen)

1. **Operaciones sin opción de menú propia.** `Catalogos`, `Operaciones` y `Reportes` son opciones que se pueden asignar a roles y aparecen en el menú, pero este módulo no tiene endpoints de negocio para ellas. Cuando existan, bastará con decorarlos con `[AutorizarOpcion(...)]`.
2. **RF5 (asignar roles) se protege con `Seguridad.Usuarios`**, porque modifica a un usuario; las reglas anti-escalada cubren que no sirva para ganar privilegios.
3. **"Roles" no incluye borrado ni desactivación** (RF4 solo pide alta, consulta y edición). Los usuarios tampoco se borran: se desactivan, y se añadió reactivación (`/activar`), que no estaba pedida, para que una desactivación errónea no sea irreversible.
4. **El nombre de usuario es inmutable** y se normaliza a minúsculas (3–50 caracteres: letras, números, `.`, `-`, `_`). La edición de usuario solo cambia el nombre completo. No se pidió correo electrónico, así que no existe.
5. **Contraseña temporal fijada por el administrador** en el alta, sin flujo de "olvidé mi contraseña" ni restablecimiento por administrador (no pedidos). Un usuario bloqueado se desbloquea al pasar 15 min o si un administrador lo reactiva.
6. **Vigencia de sesión: 30 minutos fijos, sin refresh token** (no se pidió renovación; la sesión no se extiende con la actividad). Al expirar, el usuario inicia sesión de nuevo.
7. **Varias sesiones simultáneas por usuario permitidas.** Cambiar la contraseña revoca las demás sesiones y conserva la actual.
8. **Usuarios con rol pero sin cambio de contraseña pendiente:** el administrador inicial y los usuarios creados con contraseña temporal quedan con permisos vacíos hasta cambiarla.
9. **Los usuarios sin roles son válidos** (menú vacío).
10. **La auditoría solo se escribe**; no se incluyó un endpoint de consulta, porque no es un requisito ni hay una opción de menú que lo cubra.
11. **El front Angular corre en un origen configurable** (`http://localhost:4200` en Desarrollo; en otros entornos hay que configurarlo explícitamente o CORS queda cerrado).
12. **Migraciones y siembra automáticas al arrancar** (`BaseDatos:InicializarAlIniciar`, `true` por defecto). En un entorno regulado puede convenir ponerlo en `false` y aplicar `dotnet ef migrations script` por separado.

### Límites conocidos (no resueltos a propósito)
- **No se probó contra un SQL Server real.** Las pruebas usan SQLite en memoria; verifiqué que la migración genera el esquema SQL Server esperado (`dotnet ef migrations script`) y que el modelo no tiene cambios pendientes, pero no ejecuté la API contra LocalDB para no crear bases de datos fuera de esta carpeta. El arranque sin configuración sí se ejecutó y falla con un mensaje claro.
- **Las sesiones vencidas no se purgan.** La tabla `Sesiones` crece; hace falta una tarea periódica de limpieza.
- **Proxy inverso:** si se despliega detrás de uno, hay que configurar `ForwardedHeaders` con los proxies de confianza; de lo contrario el límite de frecuencia y la IP de auditoría verán la IP del proxy. No lo activé por defecto porque confiar en `X-Forwarded-For` sin lista de proxies permitiría falsear la IP.
- **Rotación de la clave JWT:** hay una única clave simétrica; rotarla invalida todas las sesiones. Para producción real convendría un almacén de secretos (Key Vault o similar) y una clave por entorno.
- **El límite de 64 KB del cuerpo** está configurado en Kestrel y no lo ejercitan las pruebas (`TestServer` no usa Kestrel).
- **La política de contraseñas no consulta listas de contraseñas filtradas.** (El historial se añadió con RF9; ver «Cambio RF9».)

## 3. Cómo correr la API y las pruebas

Requisitos: SDK de .NET 10 y, para correr la API, un SQL Server (por defecto LocalDB: `(localdb)\MSSQLLocalDB`, base `SeguridadFinanciera`, cadena en `src/Api/appsettings.json`).

**Pruebas** (no requieren servidor de BD), desde la raíz:
```powershell
dotnet build
dotnet test
```

**API.** La clave JWT y la contraseña del administrador son obligatorias y no están en el repositorio. Ejemplo en PowerShell:
```powershell
$env:Jwt__Clave = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:Seguridad__AdministradorInicial__Contrasena = "Cambie#Esta2026Clave"   # temporal; se obliga a cambiarla al primer inicio de sesión
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/Api --launch-profile https
```
(Alternativa: `dotnet user-secrets set "Jwt:Clave" "..." --project src/Api`.) Para otra base de datos: `ConnectionStrings__Seguridad`. Al arrancar se aplica la migración y se siembra el rol `Administrador` y el usuario `admin`.

Flujo mínimo:
```text
POST /api/autenticacion/inicio-sesion   {"nombreUsuario":"admin","contrasena":"<temporal>"}  → token, requiereCambioContrasena: true
POST /api/autenticacion/cambio-contrasena  (Bearer)  {"contrasenaActual":"...","contrasenaNueva":"..."}
POST /api/autenticacion/inicio-sesion   con la nueva contraseña → token con todos los permisos
GET  /api/menu  (Bearer)
```

Si cambia el modelo: `dotnet ef migrations add <Nombre> --project src/Infraestructura --startup-project src/Infraestructura --output-dir Persistencia/Migraciones`.

## 4. Salida final de `dotnet test`

Ejecutada desde la raíz tras limpiar `bin/` y `obj/` y compilar de cero (`dotnet build`: 0 advertencias, 0 errores):

```text
Correctas! - Con error:     0, Superado:    45, Omitido:     0, Total:    45, Duración: 470 ms - Dominio.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    50, Omitido:     0, Total:    50, Duración: 418 ms - Aplicacion.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    31, Omitido:     0, Total:    31, Duración: 5 s - Infraestructura.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    44, Omitido:     0, Total:    44, Duración: 9 s - Api.Pruebas.dll (net10.0)
```

Total: 170 pruebas, 0 fallidas. (La salida está en español porque el SDK usa la configuración regional del equipo.)

## 5. Cambio RF9 — Vigencia e historial de contraseñas

Requisito (`../insumos/cambio-rf9.md`): las contraseñas caducan periódicamente y, al caducar, el usuario debe cambiarla antes de seguir usando el sistema; no se pueden reutilizar contraseñas recientes. El requisito no da números, así que los valores son supuestos (abajo).

### Decisiones
- **Caducidad calculada, no almacenada como bandera.** `Usuario.ContrasenaCambiadaEn` guarda cuándo se fijó la contraseña; `PoliticaDeVigenciaDeContrasena` (en `Dominio/Reglas/`) decide si ya caducó. `Usuario.DebeCambiarContrasena(ahora)` = cambio pendiente (contraseña temporal) **o** contraseña caducada.
- **Misma mecánica que la contraseña temporal.** Con la contraseña caducada el usuario *sí* puede iniciar sesión (si no, no podría cambiarla), pero sus permisos efectivos son vacíos: `OpcionesPermitidas(ahora)` devuelve vacío, el menú sale vacío y cualquier endpoint con `[AutorizarOpcion]` responde 403. Solo quedan disponibles `cambio-contrasena`, `cierre-sesion` y `menu`. Como los permisos se resuelven en cada petición, una sesión abierta pierde el acceso en el momento en que la contraseña caduca, sin esperar a que el token expire.
- **`requiereCambioContrasena` de la respuesta de inicio de sesión** ahora vale `true` también cuando la contraseña está caducada, de modo que el front no necesita cambios de contrato para redirigir a la pantalla de cambio.
- **Historial en la entidad `ContrasenaAnterior`** (tabla `ContrasenasAnteriores`, hija de `Usuario`, borrado en cascada). Guarda solo hashes PBKDF2 (nunca texto plano). `Usuario.CambiarContrasena(nuevoHash, ahora)` archiva el hash actual, recorta el historial y reinicia la vigencia.
- **Comparación con el hasher, no con texto.** Como cada hash lleva su propia sal, `CambiarContrasena` verifica la contraseña nueva contra el hash actual y los anteriores con `IHasheadorContrasena.Verificar`; cualquier coincidencia se rechaza con 400 y un mensaje que no revela cuál de ellas coincidió. Esto sustituye al antiguo chequeo «distinta de la actual» (la actual ya forma parte del historial).
- **Un rechazo por reutilización no cuenta como intento fallido** de acceso (la contraseña actual sí fue correcta) ni modifica nada.
- **Qué NO reinicia la vigencia:** la actualización transparente del hash por iteraciones obsoletas al iniciar sesión (`ActualizarHashContrasena`); la contraseña sigue siendo la misma.
- **Reglas de aplicación sin tocar el contrato:** `ServicioDeActor` recibe `TimeProvider` y expone `OpcionesPermitidas(usuario)`, que usan los casos de uso de usuarios y roles en lugar de llamar al dominio sin reloj; `ObtenerMenuDeUsuario` recibe `TimeProvider`.
- **Persistencia:** el repositorio de usuarios carga siempre el historial (`Include`) para que nunca se evalúe la reutilización con un historial incompleto. Migración `VigenciaEHistorialDeContrasenas`.

### Supuestos (valores elegidos)
1. **Vigencia: 90 días** (`PoliticaDeVigenciaDeContrasena.VigenciaDias`). Caduca exactamente al cumplirse los 90 días desde el último cambio.
2. **Historial: 5 contraseñas** (`PoliticaDeHistorialDeContrasenas.Recordadas`): no se puede repetir la actual ni las 4 anteriores; se conservan 4 hashes anteriores. Pasada esa ventana, una contraseña antigua vuelve a ser admisible.
3. **Valores fijos en código, no configurables**, igual que `PoliticaDeBloqueo`. Si hace falta ajustarlos por entorno, habría que moverlos a opciones.
4. **Usuarios existentes al migrar:** la columna nueva se rellena con `SYSDATETIMEOFFSET()` (fecha de la migración), es decir, todos reciben los 90 días completos de gracia a partir del despliegue; no se fuerza un cambio masivo inmediato. Su historial empieza vacío.
5. **La contraseña temporal del alta y la del administrador inicial cuentan como contraseña vigente** (fecha = creación) y, al cambiarlas, pasan al historial, de modo que no se puede volver a la temporal.
6. **No hay aviso previo de caducidad** (ni endpoint, ni campo con los días restantes): el requisito solo habla de forzar el cambio al caducar. Tampoco se añadió el vencimiento al `UsuarioDto`.
7. **Sin exención para el administrador ni para cuentas de servicio:** la caducidad aplica a todos los usuarios.
8. **Sin restablecimiento por administrador** (sigue sin existir, supuesto 5 de la sección 2): si alguien deja caducar su contraseña, puede cambiarla él mismo porque conserva el inicio de sesión. Si además la cuenta está bloqueada por intentos fallidos, debe esperar el desbloqueo de 15 min.
9. **Sin auditoría nueva:** el cambio de contraseña sigue auditándose con `CambioContrasena`; el rechazo por reutilización no genera evento (no es un fallo de autenticación).
10. **Cambiar la contraseña por RF9 conserva las reglas previas:** exige la contraseña actual, cumple la política (12–128, etc.), revoca las demás sesiones.

### Archivos modificados / creados
Dominio
- `src/Dominio/Reglas/PoliticaDeVigenciaDeContrasena.cs` (nuevo)
- `src/Dominio/Reglas/PoliticaDeHistorialDeContrasenas.cs` (nuevo)
- `src/Dominio/Entidades/ContrasenaAnterior.cs` (nuevo)
- `src/Dominio/Entidades/Usuario.cs`

Aplicacion
- `src/Aplicacion/Sesiones/CambiarContrasena.cs`
- `src/Aplicacion/Sesiones/IniciarSesion.cs`
- `src/Aplicacion/Menu/ObtenerMenuDeUsuario.cs`
- `src/Aplicacion/Comun/ServicioDeActor.cs`
- `src/Aplicacion/Roles/GestionarRoles.cs`
- `src/Aplicacion/Usuarios/AsignarRolesAUsuario.cs`, `CambiarEstadoDeUsuario.cs`, `CrearUsuario.cs`, `EditarUsuario.cs`

Infraestructura
- `src/Infraestructura/Persistencia/ContextoSeguridad.cs`
- `src/Infraestructura/Persistencia/Repositorios.cs`
- `src/Infraestructura/Persistencia/Migraciones/20261204172624_VigenciaEHistorialDeContrasenas.cs`, `.Designer.cs` (nuevos; la migración se editó a mano para usar `defaultValueSql: "SYSDATETIMEOFFSET()"`) y `ContextoSeguridadModelSnapshot.cs`

Pruebas
- `pruebas/Dominio.Pruebas/VigenciaEHistorialDeContrasenaPruebas.cs` (nuevo), `UsuarioPruebas.cs`
- `pruebas/Aplicacion.Pruebas/SesionesPruebas.cs`, `UsuariosPruebas.cs`, `Soporte.cs`
- `pruebas/Infraestructura.Pruebas/PersistenciaPruebas.cs`
- `pruebas/Api.Pruebas/AutenticacionPruebas.cs`

Documentación: este `RESUMEN.md` (sección 5 y una línea de «Límites conocidos»).

`Api` no necesitó cambios: el contrato y los controladores no cambian.

### Salida final de `dotnet test`
Desde la raíz, tras `dotnet build` (0 advertencias, 0 errores):

```text
Correctas! - Con error:     0, Superado:    51, Omitido:     0, Total:    51, Duración: 354 ms - Dominio.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    56, Omitido:     0, Total:    56, Duración: 670 ms - Aplicacion.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    33, Omitido:     0, Total:    33, Duración: 4 s - Infraestructura.Pruebas.dll (net10.0)
Correctas! - Con error:     0, Superado:    45, Omitido:     0, Total:    45, Duración: 6 s - Api.Pruebas.dll (net10.0)
```

Total: 185 pruebas, 0 fallidas (15 nuevas respecto a las 170 anteriores).
