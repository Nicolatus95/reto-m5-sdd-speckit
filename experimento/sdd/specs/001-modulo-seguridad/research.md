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

---

# Decisiones del cambio RF9 (2026-12-04)

Insumo: `../insumos/cambio-rf9.md`, que llega sin cifras. Valores por defecto y supuestos: ver *Assumptions* de la
spec. No quedaron marcadores `NEEDS CLARIFICATION`. Las decisiones siguientes se aplican sobre el código ya
implementado (ver la sección correspondiente de [plan.md](plan.md)).

## R16. La caducidad se calcula, no se almacena (FR-033, FR-034)

- **Decisión**: `Usuario` guarda `ContrasenaCambiadaUtc` (el instante en que se estableció la contraseña actual) y
  `PoliticaVigenciaContrasena` (`Dominio/Reglas/`) decide si caducó: la contraseña caduca cuando
  `ahora > ContrasenaCambiadaUtc + vigencia` (la spec dice "superar" el periodo). La vigencia se lee de
  `Seguridad:VigenciaContrasena:Dias` (90 por defecto, mínimo 1). La evaluación ocurre en `IniciarSesion` y en cada
  petición dentro de `ValidarSesion`, que ya carga al usuario, así que no añade consultas.
- **Justificación**: es la misma idea que R2 (sesión) y los permisos: el estado se deriva del tiempo en cada
  petición. Cambiar la vigencia por configuración se aplica de inmediato, sin migrar datos, y la caducidad de una
  sesión ya abierta (US7 escenario 4) sale sin trabajo extra.
- **Alternativas descartadas**:
  - *Guardar una fecha `CaducaUtc`*: cambiar la configuración exigiría recalcularla para todos los usuarios.
  - *Proceso programado que marque las contraseñas caducadas*: añade una pieza en segundo plano que el módulo no
    tiene (R2 ya descartó procesos de mantenimiento) y deja una ventana en la que una contraseña caducada sigue sirviendo.
  - *Marcar `DebeCambiarContrasena = true` al detectar la caducidad*: obligaría a escribir en peticiones de lectura y
    mezclaría las dos causas.

## R17. Una contraseña caducada permite entrar, con la sesión limitada (FR-034, FR-035)

- **Decisión**: con credenciales correctas el inicio de sesión se acepta y la sesión queda en el mismo estado
  restringido del cambio pendiente (R6): solo `SesionCualquiera` (cerrar sesión y cambiar contraseña) pasa; el menú y
  las operaciones con opción responden 403. La causa se distingue de dos formas:
  - `IniciarSesion` devuelve `debeCambiarContrasena: true` (por cualquier causa, para no romper al front existente) y
    el campo nuevo `contrasenaCaducada: true` si la causa es la caducidad.
  - Una sola fuente del cálculo: `Usuario.TieneCambioPendiente` (indicador persistente o caducidad) y
    `Usuario.ContrasenaCaducada`, en `Dominio`. `IniciarSesion` y `ValidarSesion` las consultan y `Api` no recalcula
    nada. `DebeCambiarContrasena` significa «restricción activa por cualquier causa» tanto en `SesionIniciada` como
    en `SesionAutenticada` y en el reclamo `debe_cambiar_contrasena`; se añade el reclamo `contrasena_caducada` para
    la causa. `ContrasenaVigenteHandler` solo lee los reclamos: con `debe_cambiar_contrasena` activo falla con el
    motivo `contrasena_caducada` si ese reclamo también lo está y con `cambio_contrasena_requerido` en otro caso, y
    `ResultadoAutorizacion` lo traduce a 403 con el código correspondiente. Con ambas causas gana
    `contrasena_caducada`, y un único cambio de contraseña resuelve las dos. `UsuarioDto` conserva
    `debeCambiarContrasena` como el indicador persistente (vista de administración).
- **Sin filtración antes de autenticar** (FR-035, US7.8): la caducidad solo se evalúa después de verificar el hash en
  `IniciarSesion`, de modo que un intento fallido (R4) devuelve el mismo 401 genérico y no revela nada.
- **Justificación**: RF9 pide que el usuario "debe cambiarla antes de seguir usando el sistema". Rechazar el acceso
  lo dejaría sin forma de cambiarla sin un administrador (contra SC-013) y, para el único administrador, sin
  salida. Reutilizar el mecanismo existente evita una segunda ruta de restricción.
- **Alternativa descartada**: rechazar el inicio de sesión con un 401 específico. Revelaría la caducidad a quien
  presente credenciales correctas sin ofrecerle forma de resolverla.

## R18. Historial: contraseñas anteriores como hashes, con la actual en el usuario (FR-037, FR-039)

- **Decisión**: la tabla `ContrasenasHistoricas` guarda las contraseñas **anteriores** (id, usuario, hash en el
  formato de R3, instante en que se establecieron). La contraseña actual sigue solo en `Usuario.HashContrasena`.
  "Recientes" = la actual más las `Cantidad - 1` anteriores más nuevas (`Seguridad:HistorialContrasena:Cantidad`,
  5 por defecto, mínimo 1; con 1 solo cuenta la actual). Al establecer una contraseña nueva, `Usuario` mueve la
  actual al historial y descarta las más antiguas, de modo que quedan como máximo `Cantidad - 1` filas.
  `PoliticaHistorialContrasena` (`Dominio/Reglas/`) selecciona los recientes, decide qué se poda y evalúa
  `EsReutilizada(hashes, coincide)`; el predicado `coincide` lo aporta `Aplicacion` con
  `IHasheadorContrasena.Verificar`, de modo que `Dominio` no conoce al hasheador.
- **Comparación**: cada hash lleva su propia sal, así que no se pueden comparar hashes entre sí; hay que verificar la
  contraseña candidata contra cada uno. Con 5 recientes son hasta 5 verificaciones de unos 70 ms (medición del
  quickstart, sección 4): unos 350 ms, solo al cambiar o restablecer y después de verificar la contraseña actual. El
  inicio de sesión y el menú no se ven afectados (SC-003).
- **Por qué no guardar también la actual en el historial**: `NecesitaRehash` (R3) actualiza el hash actual en un
  inicio de sesión; con una copia habría que mantener las dos sincronizadas. Las entradas históricas conservan sus
  iteraciones en el prefijo del hash y se verifican igual.
- **Justificación de seguridad**: nunca se guarda una contraseña en claro (FR-025, FR-039). El historial no sale por
  ningún DTO, respuesta, registro ni mensaje; `UsuarioDto` no cambia.
- **Alternativas descartadas**: guardar las contraseñas en claro o con cifrado reversible (viola FR-025); un hash
  rápido solo para el historial (más débil que el resto); una huella con clave del servidor (*pepper*) que permitiría
  comparar por igualdad sin verificar N hashes, pero añade gestión de un secreto nuevo que el módulo no tiene.

## R19. Orden de las verificaciones al cambiar la contraseña (FR-038)

- **Decisión**: `CambiarContrasena` conserva el orden actual y añade el historial al final: cuenta bloqueada → contraseña
  actual → política (`PoliticaContrasena`) → historial. Un rechazo por reutilización devuelve 400 `validacion` en
  `contrasenaNueva` con el mensaje de la regla, no cambia la contraseña, **no** llama a `RegistrarIntentoFallido`
  (no cuenta para el bloqueo) y guarda el evento `CambioContrasena` con resultado `Rechazado` y detalle
  `contraseña reciente`. Hoy un rechazo por política no guarda nada; aquí hay que guardar el evento antes de
  responder.
- **Justificación**: quien no conoce la contraseña actual nunca llega al historial y no obtiene información sobre él.
  La comprobación suelta de "distinta de la actual" desaparece porque la regla del historial incluye la actual.

## R20. El restablecimiento por un administrador también respeta el historial (FR-037, US7.7)

- **Decisión**: `RestablecerContrasena` carga al usuario con su historial (`ObtenerConHistorialContrasenasAsync`),
  aplica la política de contraseñas y `PoliticaHistorialContrasena`, y rechaza con 400 en `contrasenaTemporal` si la
  contraseña coincide con una reciente. Si se acepta, la anterior pasa al historial, `ContrasenaCambiadaUtc` se
  actualiza y el indicador de cambio pendiente se activa como hasta ahora.
- **Riesgo aceptado** (punto *Outstanding* de clarify): quien administra usuarios aprende que una candidata coincide
  con una reciente del usuario. Ya tiene la facultad de fijar cualquier contraseña, el mensaje no revela cuál ni
  cuándo, y no tiene forma de leer el historial; se acepta.
- **Consulta aparte**: el historial solo se carga en estos dos casos de uso. `ObtenerPorIdAsync` (usado en cada
  petición por `ValidarSesion`) no lo incluye, para no añadir una unión a cada petición.

## R21. Usuarios existentes: la migración fija la fecha (FR-040)

- **Decisión**: la migración `RF9_VigenciaHistorialContrasenas` añade `ContrasenaCambiadaUtc` como columna que acepta
  nulos, la rellena en los usuarios existentes con la hora de la migración (`SYSUTCDATETIME()`) y después la declara
  obligatoria; añade la tabla `ContrasenasHistoricas` vacía. La vigencia de los usuarios existentes cuenta desde la
  puesta en marcha del cambio y su historial arranca solo con la contraseña actual, tal como acepta la spec. Los
  usuarios nuevos y el administrador sembrado toman la fecha de `Usuario.Crear`.
- **Justificación**: el valor por defecto no se declara en el modelo porque las pruebas crean el esquema en SQLite, que
  no tiene `SYSUTCDATETIME()`; con el relleno dentro de la migración el modelo y el *snapshot* quedan sin valores por
  defecto ocultos.
- **Alternativas descartadas**: declarar el valor por defecto en el modelo (rompe SQLite); rellenar en el arranque
  (el módulo ya aplica las migraciones solo en desarrollo y no debe escribir datos de negocio al iniciar para esto).
- **Límite**: el comportamiento de la migración sobre datos reales solo se verifica contra SQL Server; va al
  quickstart como escenario manual.

## R22. Configuración y auditoría de RF9

- **Configuración**: `Seguridad:VigenciaContrasena:Dias` (90) y `Seguridad:HistorialContrasena:Cantidad` (5),
  ajustables sin cambiar la lógica. Las políticas validan en su constructor que el valor sea al menos 1 y lanzan una
  excepción clara al arrancar si no lo es.
- **Auditoría** (US6 escenario 2, FR-028): se añade la acción `CaducidadContrasena`, que `IniciarSesion` registra
  (resultado `Rechazado`, detalle `sesión limitada: contraseña caducada`) cuando el inicio de sesión queda limitado por
  caducidad. Las acciones se guardan como texto, así que no hace falta migrar datos para el valor nuevo. El rechazo por
  reutilización se registra con la acción existente `CambioContrasena` (R19). Las peticiones posteriores rechazadas con
  403 por cambio pendiente no se registran, igual que hoy con el cambio pendiente de la contraseña inicial o temporal.
- **Sin contraseñas en registros**: los detalles son texto fijo; ninguno incluye la contraseña ni hashes.
