# Research: Módulo de seguridad

**Feature**: `001-modulo-seguridad` | **Fecha**: 2026-12-03

El contexto técnico llegó cerrado por la constitución y por la instrucción del plan (.NET 10, ASP.NET Core Web API,
Clean Architecture, EF Core con SQL Server, xUnit sin servidor de base de datos), así que no quedaron marcadores
`NEEDS CLARIFICATION`. Este documento registra las decisiones de diseño que la spec deja abiertas, incluidos los
puntos de bajo impacto que `/speckit-clarify` dejó como *Outstanding*.

Verificado en el entorno: SDK de .NET `10.0.401` instalado.

## R1. Credencial de sesión: token opaco guardado en servidor

- **Decisión**: la credencial es un token aleatorio opaco de 256 bits (codificado en base64url) que viaja como
  `Authorization: Bearer <token>`. En base de datos solo se guarda su hash SHA-256 en la tabla de sesiones.
- **Justificación**: la spec exige invalidación inmediata (cierre de sesión, desactivación, cambio de contraseña:
  FR-003, FR-010, FR-022, SC-004) y que los cambios de permisos se vean sin volver a iniciar sesión (SC-005). Con un
  token autocontenido habría que consultar el servidor de todos modos para revocarlo. Con un token opaco la
  revocación y los permisos vigentes salen de una sola consulta por petición. Guardar solo el hash evita que una
  fuga de la base de datos entregue sesiones utilizables.
- **Alternativas descartadas**:
  - *JWT firmado con permisos en los claims*: los permisos quedarían congelados hasta que venza y la revocación
    exigiría una lista de bloqueo, que es el mismo estado en servidor con más piezas.
  - *Cookie de sesión*: el front es una SPA en otro origen; el requisito pide "una respuesta que permita al front
    identificar al usuario", y un token en cabecera evita añadir protección CSRF.

## R2. Vigencia de la sesión

- **Decisión**: dos límites que se evalúan en cada petición: inactividad de 30 min y duración absoluta de 8 h (los
  valores de la spec, configurables). La última actividad se actualiza como máximo una vez por minuto para no
  escribir en cada petición. El cálculo de la expiración y la frecuencia de actualización los decide
  `PoliticaSesion` (R7), no los casos de uso.
- **Justificación**: cumple FR-004 con el menor costo de escritura.
- **Pendiente diferido**: la purga de sesiones cerradas o vencidas queda fuera de este módulo (la tabla crece
  lentamente en un sistema interno); se puede añadir como tarea de mantenimiento posterior.
- **Sesiones simultáneas** (punto *Outstanding* de clarify): sin límite por usuario. FR-022 ya presupone varias
  sesiones abiertas ("las demás"), y un límite no está en los requisitos.

## R3. Hash de contraseñas: PBKDF2 integrado en .NET

- **Decisión**: `Rfc2898DeriveBytes.Pbkdf2` con HMAC-SHA256, 600 000 iteraciones, sal aleatoria de 16 bytes y hash
  de 32 bytes, guardados en un formato versionado (`v1.<iteraciones>.<sal>.<hash>`). La comparación usa
  `CryptographicOperations.FixedTimeEquals`. El número de iteraciones es configurable (las pruebas usan un valor
  bajo). Si las iteraciones guardadas son menores que las configuradas, el hash se actualiza en el siguiente inicio
  de sesión exitoso.
- **Justificación**: 600 000 iteraciones es la recomendación vigente de OWASP para PBKDF2-HMAC-SHA256, y PBKDF2 es
  el algoritmo aprobado por FIPS 140 que suelen exigir los sistemas financieros. No añade ninguna dependencia de
  terceros. Con ese costo un inicio de sesión tarda del orden de décimas de segundo, dentro del SC-003 (< 2 s).
- **Alternativas descartadas**:
  - *Argon2id*: es la opción más moderna, pero requiere un paquete de terceros no incluido en el stack.
  - *BCrypt.Net*: paquete de terceros, límite de 72 bytes de entrada.
  - *`PasswordHasher` de ASP.NET Core Identity*: arrastra el modelo de Identity, que este módulo no usa.

## R4. Resistencia a la enumeración de usuarios (FR-002, SC-007)

- **Decisión**: el inicio de sesión ejecuta siempre una verificación de hash, aunque el usuario no exista, esté
  desactivado o esté bloqueado (contra un hash ficticio calculado al arrancar). Todas las fallas devuelven el mismo
  cuerpo y el mismo código de estado (401). El motivo real solo se registra en el evento de seguridad.
- **Justificación**: la igualdad de tiempos de respuesta evita distinguir "usuario inexistente" de "contraseña
  incorrecta" (caso límite de la spec).

## R5. Bloqueo temporal por intentos fallidos (FR-027)

- **Decisión**: contadores en el propio usuario (`IntentosFallidos`, `BloqueadoHastaUtc`). Al llegar a 5 intentos
  fallidos consecutivos se fija el bloqueo a ahora + 15 min y se registra el evento de bloqueo. Los intentos hechos
  durante el bloqueo no cuentan ni lo extienden. Un inicio exitoso reinicia el contador, y si el bloqueo ya venció
  el contador también se reinicia. Los nombres inexistentes no tienen estado que bloquear.
- **Concurrencia** (caso límite de intentos simultáneos): el usuario lleva un token de concurrencia optimista; si
  dos intentos fallidos chocan, el segundo relee y reintenta, de modo que el conteo es consistente.
- **Cambio de contraseña**: los fallos al confirmar la contraseña actual (`cambiar-contrasena`) usan el mismo contador y
  el mismo bloqueo, para que una sesión robada no sirva para adivinar la contraseña. Mientras la cuenta está bloqueada
  esa confirmación no se verifica y se rechaza igual que una contraseña actual incorrecta (400 `validacion`). El bloqueo
  no cierra sesiones abiertas. Un cambio exitoso reinicia el contador. Cada fallo y el bloqueo se registran como
  eventos (`CambioContrasena` fallido, `Bloqueo`).
- **Alternativa descartada**: limitar por dirección IP con el limitador de tasa del framework. No está en los
  requisitos y complicaría los entornos detrás de proxy; queda como mejora posterior.

## R6. Autorización por opción de menú (RF7, SC-001)

- **Decisión**: se registra una política por cada opción del catálogo (`Opcion:Seguridad.Usuarios`, etc.) más dos
  políticas de sesión (`SesionConContrasenaVigente` y `SesionCualquiera`). El atributo `[Authorize(Policy = ...)]`
  se aplica a cada acción de controlador. La política de respaldo (*fallback*) exige sesión válida, de modo que una
  acción sin atributo nunca queda abierta; solo el inicio de sesión lleva `[AllowAnonymous]`. Los permisos se
  calculan en cada petición con los roles vigentes en base de datos.
- **Cobertura verificable**: una prueba por reflexión recorre todas las acciones y falla si alguna no declara
  `AllowAnonymous` o una política, lo que respalda SC-001 incluso para operaciones futuras.
- **Contraseña pendiente de cambio** (US5, escenario 4; US4, escenario 7): las políticas `Opcion:*` y
  `SesionConContrasenaVigente` rechazan con 403 si el usuario tiene el cambio pendiente; solo `SesionCualquiera`
  (cerrar sesión y cambiar contraseña) lo permite.
- **Rechazos auditados**: un `IAuthorizationMiddlewareResultHandler` registra el evento por falta de permiso.

## R7. Dónde viven las reglas (constitución II)

Las reglas de negocio puras van en `Dominio/Reglas/`:

| Regla | Contenido |
|---|---|
| `PoliticaContrasena` | longitud 12–128; mayúscula, minúscula, número y símbolo; no contiene el nombre de usuario; no contiene (sin distinguir mayúsculas ni acentos) ninguna de estas palabras: `password`, `contrasena`, `qwerty`, `admin`, `welcome`, `letmein`, `changeme`, `123456`, `abcdef`, `finanzas`; sin 4 o más caracteres idénticos seguidos ni secuencias consecutivas ascendentes o descendentes de 4 o más (`abcd`, `4321`) |
| `PoliticaBloqueo` | decide si un intento fallido produce bloqueo y calcula su fin |
| `PoliticaSesion` | decide si una sesión sigue vigente (inactividad y duración absoluta), calcula la expiración absoluta al abrirla (inicio + 8 h) y decide cuándo toca actualizar la última actividad (si pasó 1 minuto o más) |
| `CalculoPermisos` | unión de las opciones de los roles, sin repeticiones |
| `ReglaNombreUsuario` | formato del nombre de usuario |
| `ReglaAdministracion` | quién es administrador (usuario activo con `Seguridad.Usuarios` y `Seguridad.Roles` por la unión de sus roles), cuántos administradores activos hay en un conjunto de usuarios y si una desactivación es una autodesactivación (FR-031, FR-032) |

Los casos de uso en `Aplicacion` solo orquestan y dependen de interfaces; las implementaciones están en
`Infraestructura` (constitución III). Ni los casos de uso ni los repositorios reimplementan estas reglas: por
ejemplo, el repositorio devuelve los usuarios activos con sus roles y opciones y `ReglaAdministracion` decide
quiénes son administradores (constitución II).

## R8. Persistencia y pruebas sin servidor (constitución IV)

- **Decisión**: EF Core 10 con el proveedor de SQL Server en producción. Las pruebas se reparten así:
  - `Dominio.Pruebas`: puras, sin dependencias.
  - `Aplicacion.Pruebas`: casos de uso con dobles escritos a mano en memoria (sin librerías de *mocking*).
  - `Infraestructura.Pruebas`: mapeos, restricciones únicas, repositorios, hasheador y sembrado, contra SQLite en
    memoria. SQLite no es un servidor y se ejecuta dentro del proceso de prueba.
  - `Api.Pruebas`: pruebas de integración HTTP con `WebApplicationFactory`, sustituyendo el proveedor por SQLite en
    memoria.
- **Reglas para que ambos proveedores se comporten igual**: instantes como `DateTime` en UTC (no `DateTimeOffset`,
  que SQLite no ordena ni compara de forma fiable); token de concurrencia manual de tipo entero (no `rowversion`,
  exclusivo de SQL Server); índices únicos sobre columnas normalizadas.
- **Límite conocido**: SQLite no demuestra el comportamiento de bloqueo de SQL Server. Lo que depende de él (el
  aislamiento transaccional de R9) se verifica por el token de concurrencia, que sí se comporta igual.
- **SQLite y la constitución**: el proveedor SQLite es una dependencia exclusiva de los proyectos de prueba. No
  forma parte del stack de producción (SQL Server con EF Core), no requiere un servidor y no cambia ningún elemento
  del stack que fija la constitución, por lo que no necesita enmienda.
- **Alternativa descartada**: el proveedor *InMemory* de EF Core, que ignora restricciones únicas y relaciones y
  daría una falsa sensación de cobertura.
- **Tiempo**: `TimeProvider` estándar inyectado; en pruebas, `FakeTimeProvider`
  (`Microsoft.Extensions.TimeProvider.Testing`).

## R9. No quedarse sin administración (FR-031, FR-032, SC-009)

- **Decisión**: "administrador" es todo usuario activo que, por la unión de sus roles, tiene a la vez
  `Seguridad.Usuarios` y `Seguridad.Roles`; esa definición y el conteo viven en `ReglaAdministracion`
  (`Dominio/Reglas/`, R7). Las operaciones que pueden reducir ese conjunto (desactivar usuario, editar rol, asignar
  o retirar roles) se ejecutan en una transacción: aplican el cambio, `ProtectorAdministracion` (`Aplicacion`,
  solo orquesta) obtiene del repositorio los usuarios activos con sus roles y opciones, `ReglaAdministracion`
  cuenta los administradores y, si el resultado es cero, se revierte y se responde con conflicto. Además actualizan una
  fila única de control (`ControlAdministracion`) con token de concurrencia, de modo que dos operaciones
  simultáneas que se afecten entre sí no pueden confirmarse ambas.
- **Justificación**: cubre el caso en que dos administradores se quitan el acceso mutuamente al mismo tiempo, que
  una verificación previa no detecta. Funciona igual en SQL Server y SQLite.
- **Autodesactivación** (FR-032): se rechaza con `ReglaAdministracion`, que compara el usuario actor con el objetivo.
- **Volumen**: cargar los usuarios activos con sus roles es aceptable porque el sistema es interno y tiene a lo sumo
  cientos de usuarios.
- **Alternativa descartada**: aislamiento `Serializable`, que depende del proveedor y no se puede probar sin SQL
  Server.

## R10. Sembrado de datos iniciales (FR-023, FR-024)

- **Decisión**:
  - El catálogo de opciones de menú se siembra con `HasData` en la migración (es fijo).
  - El rol `Administrador` y el usuario administrador se crean al arrancar mediante un inicializador idempotente
    de `Infraestructura`, porque necesitan el hash de una contraseña.
  - La contraseña inicial se lee de la configuración (`Seguridad:AdministradorInicial:Contrasena`: variable de
    entorno o *user-secrets*). Si el administrador no existe y no hay contraseña configurada, el arranque falla con
    un mensaje claro: no existe ninguna contraseña por defecto.
  - La cuenta se crea con el cambio de contraseña pendiente (FR-024).
- **Migraciones**: se incluyen en `Infraestructura`; el arranque las aplica solo cuando
  `Seguridad:AplicarMigraciones` es verdadero (por defecto en desarrollo).

## R11. Contrato de errores y validación (FR-029)

- **Decisión**: los casos de uso devuelven un `Resultado` con un tipo de error (`Validacion`, `NoEncontrado`,
  `Conflicto`, `NoAutenticado`, `Prohibido`); la capa `Api` lo traduce a `ProblemDetails` (RFC 9457) con un código
  estable. Las excepciones no controladas pasan por un `IExceptionHandler` que devuelve un 500 genérico sin trazas.
  La validación de formato vive en las reglas del dominio y en los casos de uso, sin librerías adicionales. Los
  errores de validación de modelo y de enlace JSON que genera el propio framework (cuerpo vacío, mal formado o con
  tipos incorrectos) se redirigen al mismo formato con `codigo` `validacion` y `errores` por campo mediante
  `ApiBehaviorOptions.InvalidModelStateResponseFactory`, de modo que ninguna respuesta de error escapa del contrato.
- **Justificación**: evita usar excepciones como control de flujo y garantiza que ningún detalle interno llegue al
  cliente.

## R12. CORS y transporte (FR-030)

- **Decisión**: una política CORS con orígenes tomados de `Cors:OrigenesPermitidos`; con la lista vacía no se
  permite ningún origen. Se permiten las cabeceras `Authorization` y `Content-Type`. En entornos no locales se
  activan la redirección a HTTPS y HSTS, y se admite `ForwardedHeaders` cuando hay un proxy que termina TLS. Las
  respuestas de autenticación llevan `Cache-Control: no-store`.

## R13. Auditoría (FR-028, SC-008)

- **Decisión**: tabla `EventosSeguridad` de solo inserción, con fecha y hora UTC, actor (id y nombre de usuario tal
  como se presentó), acción, resultado y un detalle corto sin datos sensibles. Las operaciones exitosas escriben su
  evento en la misma transacción que el cambio (el detalle se trunca a 200 caracteres, límite de `EventoSeguridad.Detalle`, y los casos de uso nunca lo construyen con contraseñas ni tokens); los fallos (inicio de sesión fallido, bloqueo, rechazos) se
  persisten aunque la operación no prosiga. No hay operaciones de borrado ni de consulta en este módulo, así que la
  conservación de 12 meses se cumple por construcción.
- **Nombre de usuario en intentos fallidos**: como alguien podría escribir su contraseña en el campo de usuario,
  el evento guarda el nombre presentado solo si cumple el formato permitido (R14); en otro caso guarda el marcador
  `(formato inválido)`. Así una contraseña tecleada por error no queda en los registros.

## R14. Decisiones menores sobre puntos *Outstanding* de la spec

- **Formato del nombre de usuario**: 3 a 50 caracteres entre letras, dígitos, `.`, `_` y `-`; la unicidad no
  distingue mayúsculas (columna normalizada). El nombre de usuario no se puede editar después del alta.
- **Bloqueo de la cuenta del administrador por un atacante**: se acepta el riesgo; el bloqueo vence solo a los
  15 min y la spec no prevé desbloqueo manual.
- **Desactivar y reactivar**: se hace con la edición del usuario (`activo`), con el mismo permiso. Reactivar no
  restablece contadores de bloqueo salvo que el bloqueo ya haya vencido.
- **Asignación de roles**: una operación que reemplaza el conjunto completo de roles del usuario (agregar y retirar
  en un solo paso).
- **Paginación**: los listados aceptan `pagina` y `tamano` (máximo 100).
- **Concurrencia en roles y usuarios**: `Rol.Version` y `Usuario.Version` son solo tokens de concurrencia de la base
  de datos; la solicitud del cliente no lleva versión. Un choque se informa como 409 `conflicto`, que el contrato debe
  describir además de los nombres duplicados y de la pérdida de administración.

## R15. Lectura del contrato en las pruebas

- **Decisión**: las pruebas que comparan rutas, métodos y opciones de menú con `contracts/api-seguridad.openapi.yaml`
  usan un lector de texto mínimo en `tests/Api.Pruebas/Apoyo/LectorContrato.cs`, basado en la sangría de 2 espacios del
  archivo, sin añadir ninguna librería YAML. El lector extrae ruta, método, `x-opcion-menu` y `x-solo-sesion`.
- **Justificación**: el contrato tiene una estructura regular y mantener cero dependencias nuevas es coherente con el
  resto del plan.
