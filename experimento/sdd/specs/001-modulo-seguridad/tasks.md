---

description: "Task list for the security module (001-modulo-seguridad)"
---

# Tasks: Módulo de seguridad

**Input**: Design documents from `/specs/001-modulo-seguridad/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/api-seguridad.openapi.yaml, quickstart.md

**Tests**: se incluyen tareas de pruebas porque la constitución (IV) exige pruebas xUnit sin servidor de base de datos y la spec pide verificación por operación (SC-001). Dentro de cada historia, las pruebas se escriben antes de la implementación y deben fallar primero.

**Organization**: las tareas se agrupan por historia de usuario, en el orden de prioridad de la spec (P1, P1, P2, P2, P2, P3). La Fase 2 concentra lo que necesitan todas las historias.

**Cambio RF9 (2026-12-04)**: este archivo conserva las tareas T001 a T133 del módulo original, ya hechas, y añade las del cambio de requisito RF9 en las Fases 10 a 12 (T134 a T181), que modifican el código existente. Los IDs no se renumeran.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede ejecutar en paralelo (archivos distintos, sin dependencia de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1…US7); no se usa en Setup, Foundational ni Polish
- Los campos con restricciones citan `data-model.md` y su `Entidad.campo`; no se repiten las restricciones aquí

## Path Conventions

Rutas relativas a la raíz de la solución, según plan.md: `src/Dominio`, `src/Aplicacion`, `src/Infraestructura`, `src/Api` y `tests/<Capa>.Pruebas`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Estructura de la solución y de los ocho proyectos definidos en plan.md (cuatro de código y cuatro de pruebas, uno por capa).

- [X] T001 Crear la solución `Seguridad.slnx` en la raíz con `dotnet new sln --format slnx` y las carpetas `src/` y `tests/`.
- [X] T002 [P] Crear `Directory.Build.props` en la raíz: `net10.0`, `Nullable` e `ImplicitUsings` habilitados y `TreatWarningsAsErrors` en `true`.
- [X] T003 [P] Crear `Directory.Packages.props` en la raíz con gestión central de paquetes y versiones estables compatibles con `net10.0` de: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, xUnit con su runner (la variante de la plantilla de .NET 10) y `Microsoft.NET.Test.Sdk`.
- [X] T004 [P] Crear `src/Dominio/Dominio.csproj` (biblioteca de clases, sin ninguna referencia a proyectos ni a paquetes).
- [X] T005 [P] Crear `src/Aplicacion/Aplicacion.csproj` (biblioteca de clases) con referencia solo a `Dominio`.
- [X] T006 [P] Crear `src/Infraestructura/Infraestructura.csproj` con referencias a `Aplicacion` y `Dominio` y los paquetes `Microsoft.EntityFrameworkCore.SqlServer` y `Microsoft.EntityFrameworkCore.Design`.
- [X] T007 [P] Crear `src/Api/Api.csproj` (ASP.NET Core Web API con controladores) con referencias a `Aplicacion` e `Infraestructura`, el paquete `Microsoft.AspNetCore.OpenApi` y un `UserSecretsId`.
- [X] T008 [P] Crear `tests/Dominio.Pruebas/Dominio.Pruebas.csproj` (xUnit) con referencia a `Dominio`.
- [X] T009 [P] Crear `tests/Aplicacion.Pruebas/Aplicacion.Pruebas.csproj` (xUnit) con referencias a `Aplicacion` y `Dominio` y el paquete `Microsoft.Extensions.TimeProvider.Testing`.
- [X] T010 [P] Crear `tests/Infraestructura.Pruebas/Infraestructura.Pruebas.csproj` (xUnit) con referencias a `Infraestructura`, `Aplicacion` y `Dominio` y el paquete `Microsoft.EntityFrameworkCore.Sqlite`.
- [X] T011 [P] Crear `tests/Api.Pruebas/Api.Pruebas.csproj` (xUnit) con referencias a `Api`, `Infraestructura`, `Aplicacion` y `Dominio` y los paquetes `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.EntityFrameworkCore.Sqlite` y `Microsoft.Extensions.TimeProvider.Testing`.
- [X] T012 Agregar los ocho proyectos a `Seguridad.slnx` y comprobar que `dotnet build` y `dotnet test` terminan sin errores desde la raíz (aún sin código ni pruebas).

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Dominio base, abstracciones, persistencia, sembrado de datos y la infraestructura HTTP de autenticación que necesitan todas las historias.

**⚠️ CRITICAL**: ninguna historia puede empezar hasta completar esta fase.

### Dominio

- [X] T013 [P] Crear `src/Dominio/Constantes/OpcionesMenu.cs` (los cinco códigos del catálogo y la lista `Todas`) y `src/Dominio/Entidades/OpcionMenu.cs` según data-model.md `OpcionMenu.Codigo` y `OpcionMenu.Nombre`.
- [X] T014 [P] Crear en `src/Dominio/Entidades/` los enums `AccionSeguridad`, `ResultadoSeguridad` y `MotivoCierreSesion` con exactamente los valores de data-model.md `EventoSeguridad.Accion`, `EventoSeguridad.Resultado` y `Sesion.MotivoCierre`.
- [X] T015 [P] Crear `src/Dominio/Reglas/ReglaNombreUsuario.cs`: validación de formato y normalización a mayúsculas invariantes, según data-model.md `Usuario.NombreUsuario` y `Usuario.NombreUsuarioNormalizado`.
- [X] T016 [P] Crear `src/Dominio/Reglas/PoliticaContrasena.cs` (FR-026, research.md R7): parámetros tomados de la configuración, que devuelve la lista de reglas incumplidas; rechaza contraseñas con el nombre de usuario, de una lista corta de contraseñas triviales, con secuencias o repeticiones obvias, y de más de 128 caracteres.
- [X] T017 [P] Crear `src/Dominio/Reglas/PoliticaSesion.cs`: decide si una sesión sigue vigente por inactividad y por duración absoluta, calcula la expiración absoluta al abrirla y decide cuándo actualizar la última actividad (a partir de 1 minuto; research.md R7), según data-model.md `Sesion.InicioUtc`, `Sesion.UltimaActividadUtc`, `Sesion.ExpiraUtc` y `Sesion.CerradaUtc`.
- [X] T018 [P] Crear `src/Dominio/Reglas/PoliticaBloqueo.cs`: decide si un intento fallido produce bloqueo y calcula su fin, según data-model.md `Usuario.IntentosFallidos` y `Usuario.BloqueadoHastaUtc` (research.md R5).
- [X] T019 Crear `src/Dominio/Entidades/Rol.cs` implementando data-model.md `Rol.Id`, `Rol.Nombre`, `Rol.NombreNormalizado`, `Rol.Opciones` y `Rol.Version`, con validación de nombre y de que las opciones sean del catálogo.
- [X] T020 Crear `src/Dominio/Entidades/Usuario.cs` implementando data-model.md `Usuario.Id`, `Usuario.NombreUsuario`, `Usuario.NombreUsuarioNormalizado`, `Usuario.NombreCompleto`, `Usuario.HashContrasena`, `Usuario.Activo`, `Usuario.DebeCambiarContrasena`, `Usuario.IntentosFallidos`, `Usuario.BloqueadoHastaUtc`, `Usuario.CreadoUtc`, `Usuario.Version` y `Usuario.Roles`, con los comportamientos `Desactivar`, `Reactivar`, `RegistrarIntentoFallido`, `RegistrarInicioExitoso`, `EstablecerContrasena` y `AsignarRoles` y las transiciones de estado de ese documento.
- [X] T021 [P] Crear `src/Dominio/Entidades/Sesion.cs` implementando data-model.md `Sesion.Id`, `Sesion.UsuarioId`, `Sesion.HashToken`, `Sesion.InicioUtc`, `Sesion.UltimaActividadUtc`, `Sesion.ExpiraUtc`, `Sesion.CerradaUtc` y `Sesion.MotivoCierre`, con `Cerrar(motivo, ahoraUtc)`.
- [X] T022 [P] Crear `src/Dominio/Entidades/EventoSeguridad.cs` (solo inserción) implementando data-model.md `EventoSeguridad.Id`, `EventoSeguridad.FechaUtc`, `EventoSeguridad.ActorUsuarioId`, `EventoSeguridad.ActorNombreUsuario`, `EventoSeguridad.Accion`, `EventoSeguridad.Resultado`, `EventoSeguridad.ObjetivoId` y `EventoSeguridad.Detalle`; el nombre de actor que no cumple `ReglaNombreUsuario` se guarda como `(formato inválido)` (research.md R13).
- [X] T023 [P] Crear `src/Dominio/Reglas/ReglaAdministracion.cs` (FR-031, FR-032; research.md R7 y R9): `EsAdministrador(Usuario)` (activo y con `Seguridad.Usuarios` y `Seguridad.Roles` por la unión de sus roles), `ContarAdministradoresActivos(IEnumerable<Usuario>)` y `EsAutodesactivacion(actorId, objetivoId)`; ningún otro proyecto reimplementa esta definición (constitución II).

### Pruebas de Dominio

- [X] T024 [P] Crear `tests/Dominio.Pruebas/Reglas/ReglaNombreUsuarioPruebas.cs`: longitudes límite 2/3/50/51, caracteres permitidos y prohibidos y normalización sin distinguir mayúsculas.
- [X] T025 [P] Crear `tests/Dominio.Pruebas/Reglas/PoliticaContrasenaPruebas.cs`: cada regla incumplida por separado, contraseña válida, igual al nombre de usuario, trivial y de más de 128 caracteres.
- [X] T026 [P] Crear `tests/Dominio.Pruebas/Reglas/PoliticaSesionPruebas.cs`: vigente, vencida por inactividad (30 min), vencida por duración absoluta (8 h) y cerrada, con límites exactos; cálculo de la expiración (inicio + 8 h) y `DebeActualizarActividad` (falso por debajo de 1 min y verdadero desde 1 min).
- [X] T027 [P] Crear `tests/Dominio.Pruebas/Reglas/PoliticaBloqueoPruebas.cs`: bloqueo exactamente al quinto intento fallido consecutivo y cálculo del fin del bloqueo (15 min).
- [X] T028 [P] Crear `tests/Dominio.Pruebas/Entidades/UsuarioPruebas.cs`: desactivar y reactivar conservan roles y hash, contador de fallos, bloqueo, reinicio del contador al éxito o al vencer el bloqueo, y `EstablecerContrasena` con y sin cambio obligatorio.
- [X] T029 [P] Crear `tests/Dominio.Pruebas/Reglas/ReglaAdministracionPruebas.cs`: administrador por la unión de dos roles (uno con cada opción de seguridad), usuario desactivado o con una sola opción no cuenta, conteo de varios administradores y autodesactivación.

### Aplicación: base y casos de uso transversales

- [X] T030 [P] Crear en `src/Aplicacion/Comun/`: `Resultado.cs` y `Resultado<T>` con `Error` (tipos `Validacion`, `NoEncontrado`, `Conflicto`, `NoAutenticado`, `Prohibido`, código estable y mensajes por campo), `Pagina<T>`, y el marcador `ICasoDeUso` (research.md R11).
- [X] T031 [P] Crear `src/Aplicacion/Comun/OpcionesSeguridad.cs`: clases de opciones de la sección `Seguridad` con las claves y valores por defecto de la tabla de configuración de data-model.md (política de contraseña, bloqueo, sesión, hash, administrador inicial, migraciones).
- [X] T032 [P] Crear en `src/Aplicacion/Abstracciones/` las interfaces `IRepositorioUsuarios` (obtener por id y por nombre normalizado, agregar, listar paginado, listar los usuarios activos con sus roles y las opciones de cada rol, para que `ReglaAdministracion` decida quiénes son administradores), `IRepositorioRoles`, `IRepositorioSesiones` (agregar, obtener por `Sesion.HashToken`, cerrar todas las sesiones de un usuario con motivo y excepción opcional) e `IRepositorioEventosSeguridad`; las historias posteriores solo añaden miembros si lo necesitan.
- [X] T033 [P] Crear en `src/Aplicacion/Abstracciones/`: `IUnidadDeTrabajo` (`GuardarCambiosAsync` que devuelve `Conflicto` ante un choque de concurrencia; `EjecutarEnTransaccionAsync(Func<Task<Resultado>>)` que revierte si el resultado es un fallo; `ProtegerAdministracion()`), `IHasheadorContrasena` (hash, verificación, `HashFicticio`, `NecesitaRehash`) e `IGeneradorTokens` (token opaco y su hash SHA-256).
- [X] T034 Crear `src/Aplicacion/Comun/ProtectorAdministracion.cs` (FR-031, FR-032; research.md R9): solo orquesta; invoca `ProtegerAdministracion()`, obtiene los usuarios activos con sus roles y opciones y delega en `ReglaAdministracion` el conteo y la autodesactivación; devuelve `Conflicto` si el cambio deja cero administradores o es una autodesactivación.
- [X] T035 Crear `src/Aplicacion/Auditoria/RegistrarEventoSeguridad.cs` (FR-028): recibe actor, acción, resultado, objetivo y un detalle de texto libre; guarda el evento con la hora de `TimeProvider`, trunca el detalle al máximo de data-model.md `EventoSeguridad.Detalle` y guarda `(formato inválido)` cuando el nombre de actor no cumple `ReglaNombreUsuario` (data-model.md `EventoSeguridad.ActorNombreUsuario`); los casos de uso nunca le pasan contraseñas ni tokens.
- [X] T036 Crear `src/Aplicacion/Autenticacion/ValidarSesion.cs`: obtiene la sesión por el hash del token, aplica `PoliticaSesion`, exige usuario activo y actualiza `Sesion.UltimaActividadUtc` solo cuando `PoliticaSesion` lo indica (como máximo una vez por minuto; research.md R2); devuelve el identificador de usuario, el de sesión, el nombre y `Usuario.DebeCambiarContrasena`.

### Pruebas de Aplicación (dobles incluidos)

- [X] T037 [P] Crear en `tests/Aplicacion.Pruebas/Dobles/` repositorios en memoria y `UnidadDeTrabajoEnMemoria` (la transacción revierte restaurando una copia de los almacenes) que implementan las interfaces de `Aplicacion/Abstracciones`, sin librerías de *mocking*.
- [X] T038 [P] Crear `tests/Aplicacion.Pruebas/Dobles/HasheadorFalso.cs`, `GeneradorTokensFalso.cs` y `EscenarioPrueba.cs` (constructor de escenarios con `FakeTimeProvider`, opciones por defecto, administrador inicial, y atajos para crear usuarios, roles y sesiones).
- [X] T039 [P] Crear `tests/Aplicacion.Pruebas/Comun/ProtectorAdministracionPruebas.cs`: rechaza dejar cero administradores, rechaza la autodesactivación, permite el cambio con otro administrador y revierte la transacción.
- [X] T040 [P] Crear `tests/Aplicacion.Pruebas/Autenticacion/ValidarSesionPruebas.cs` y `tests/Aplicacion.Pruebas/Auditoria/RegistrarEventoSeguridadPruebas.cs`: sesión válida, vencida por inactividad y por duración absoluta, cerrada, usuario desactivado, actualización de actividad a lo sumo una vez por minuto; el evento guarda fecha, actor, acción y resultado sin secretos, trunca un detalle de más de 200 caracteres y usa `(formato inválido)` para un nombre de actor inválido.

### Infraestructura

- [X] T041 Crear `src/Infraestructura/Persistencia/SeguridadDbContext.cs` y la entidad técnica `ControlAdministracion`: conversión de instantes a `DateTime` UTC, incremento de data-model.md `Usuario.Version` y `Rol.Version` en cada actualización como token de concurrencia, y `ApplyConfigurationsFromAssembly`.
- [X] T042 [P] Crear en `src/Infraestructura/Persistencia/Configuraciones/` `UsuarioConfiguracion.cs`, `RolConfiguracion.cs` y `OpcionMenuConfiguracion.cs`: longitudes, índices únicos y obligatoriedad de data-model.md `Usuario.NombreUsuario`, `Usuario.NombreUsuarioNormalizado`, `Usuario.NombreCompleto`, `Rol.Nombre`, `Rol.NombreNormalizado`, `OpcionMenu.Codigo`, las tablas `UsuarioRol` y `RolOpcion` (claves compuestas y borrado en cascada según data-model.md) y la siembra del catálogo con `HasData`.
- [X] T043 [P] Crear en `src/Infraestructura/Persistencia/Configuraciones/` `SesionConfiguracion.cs` y `EventoSeguridadConfiguracion.cs`: índice único de data-model.md `Sesion.HashToken`, índices de `Sesion.UsuarioId` y `EventoSeguridad.FechaUtc`, longitud máxima de `EventoSeguridad.Detalle` y conversión de los enums `Sesion.MotivoCierre`, `EventoSeguridad.Accion` y `EventoSeguridad.Resultado`.
- [X] T044 [P] Crear `src/Infraestructura/Persistencia/FabricaSeguridadDbContext.cs` (`IDesignTimeDbContextFactory<SeguridadDbContext>`): permite generar migraciones sin el proyecto `Api`, con una cadena de conexión ficticia y sin credenciales que nunca se usa para conectar.
- [X] T045 Generar la migración inicial `Inicial` en `src/Infraestructura/Persistencia/Migraciones/` con `dotnet ef migrations add Inicial` (usa `FabricaSeguridadDbContext`) y revisar que incluya los índices únicos, el token de concurrencia y la siembra del catálogo.
- [X] T046 [P] Crear `src/Infraestructura/Persistencia/RepositorioUsuarios.cs` implementando `IRepositorioUsuarios`, incluido el listado de usuarios activos con sus roles y las opciones de cada rol (sin decidir quién es administrador: eso lo hace `ReglaAdministracion`).
- [X] T047 [P] Crear `src/Infraestructura/Persistencia/RepositorioRoles.cs` implementando `IRepositorioRoles`.
- [X] T048 [P] Crear `src/Infraestructura/Persistencia/RepositorioSesiones.cs` y `RepositorioEventosSeguridad.cs` implementando `IRepositorioSesiones` y `IRepositorioEventosSeguridad`.
- [X] T049 Crear `src/Infraestructura/Persistencia/UnidadDeTrabajo.cs` implementando `IUnidadDeTrabajo`: transacción con reversión, conversión de `DbUpdateConcurrencyException` en `Conflicto` y `ProtegerAdministracion()` que actualiza `ControlAdministracion`.
- [X] T050 [P] Crear `src/Infraestructura/Seguridad/HasheadorPbkdf2.cs` (research.md R3): PBKDF2-HMAC-SHA256, sal de 16 bytes, hash de 32 bytes, formato versionado `v1.<iteraciones>.<sal>.<hash>` para data-model.md `Usuario.HashContrasena`, comparación en tiempo constante, `HashFicticio` y `NecesitaRehash`.
- [X] T051 [P] Crear `src/Infraestructura/Seguridad/GeneradorTokens.cs`: token aleatorio de 256 bits en base64url y su hash SHA-256 para data-model.md `Sesion.HashToken`.
- [X] T052 Crear `src/Infraestructura/Persistencia/InicializadorDatos.cs` (FR-023, FR-024, research.md R10): crea de forma idempotente el rol `Administrador` con todas las opciones y el usuario administrador con data-model.md `Usuario.DebeCambiarContrasena` en verdadero, leyendo la contraseña de la configuración y validándola con `PoliticaContrasena`; si no existe el administrador y falta la contraseña, falla con un mensaje claro.
- [X] T053 Crear `src/Infraestructura/ExtensionesInfraestructura.cs` con `AgregarInfraestructura`: registra `SeguridadDbContext` con SQL Server (`ConnectionStrings:Seguridad`), repositorios, unidad de trabajo, hasheador, generador de tokens, `TimeProvider.System` e `InicializadorDatos`.

### Pruebas de Infraestructura

- [X] T054 [P] Crear `tests/Infraestructura.Pruebas/ContextoSqlite.cs`: fábrica de `SeguridadDbContext` sobre una conexión SQLite en memoria abierta, con el esquema creado y el catálogo sembrado.
- [X] T055 [P] Crear `tests/Infraestructura.Pruebas/Seguridad/HasheadorPbkdf2Pruebas.cs` y `GeneradorTokensPruebas.cs`: hash distinto por sal, verificación correcta e incorrecta, formato versionado, `NecesitaRehash`, tokens únicos y hash determinista.
- [X] T056 [P] Crear `tests/Infraestructura.Pruebas/Persistencia/RestriccionesPruebas.cs`: unicidad sin distinguir mayúsculas de data-model.md `Usuario.NombreUsuarioNormalizado` y `Rol.NombreNormalizado`, unicidad de `Sesion.HashToken`, choque del token `Usuario.Version`, longitud de `EventoSeguridad.Detalle` y catálogo sembrado.
- [X] T057 [P] Crear `tests/Infraestructura.Pruebas/Persistencia/RepositoriosPruebas.cs`: consultas de los repositorios y listado de usuarios activos con sus roles y opciones (roles múltiples; los usuarios desactivados no aparecen).
- [X] T058 [P] Crear `tests/Infraestructura.Pruebas/Persistencia/UnidadDeTrabajoPruebas.cs`: reversión de la transacción y conflicto entre dos operaciones simultáneas que actualizan `ControlAdministracion`.
- [X] T059 [P] Crear `tests/Infraestructura.Pruebas/Persistencia/InicializadorDatosPruebas.cs`: crea administrador y rol, es idempotente, el hash no es la contraseña en claro, el cambio de contraseña queda pendiente y falla sin contraseña configurada.

### Api: autenticación, errores y arranque

- [X] T060 [P] Crear `src/Api/Contratos/RespuestasProblema.cs`: traducción de `Resultado`/`Error` a `ProblemDetails` (RFC 9457) con `codigo` estable y `errores` por campo, según el esquema `ProblemDetails` de `contracts/api-seguridad.openapi.yaml`.
- [X] T061 [P] Crear `src/Api/Contratos/ConfiguracionValidacion.cs` (FR-029; research.md R11): `ApiBehaviorOptions.InvalidModelStateResponseFactory` y el tratamiento de los errores de enlace JSON (cuerpo vacío, mal formado o con tipos incorrectos) para responder 400 `ProblemDetails` con `codigo` `validacion` y `errores` por campo, según el esquema `ProblemDetails` de `contracts/api-seguridad.openapi.yaml`.
- [X] T062 [P] Crear `src/Api/Middleware/ManejadorExcepciones.cs` (`IExceptionHandler`): responde 500 con `codigo` `error_interno` y sin trazas ni nombres internos (FR-029).
- [X] T063 [P] Crear `src/Api/Autenticacion/AutenticacionTokenOpaco.cs`: lee `Authorization: Bearer`, invoca `ValidarSesion`, construye el principal con usuario, sesión y `debe_cambiar_contrasena`, y responde 401 como `no_autenticado`.
- [X] T064 Crear `src/Api/Autenticacion/PoliticasBase.cs`: política de respaldo que exige sesión válida, política `SesionCualquiera` y política `SesionConContrasenaVigente` (research.md R6) con su requisito, de modo que una acción sin atributo nunca queda abierta.
- [X] T065 Crear `src/Api/Middleware/ResultadoAutorizacion.cs` (`IAuthorizationMiddlewareResultHandler`): 401 `no_autenticado`, 403 `prohibido` y 403 `cambio_contrasena_requerido` como `ProblemDetails`.
- [X] T066 Crear `src/Api/Program.cs` y `src/Api/ExtensionesApi.cs`: enlaza la sección `Seguridad`, registra por convención todos los `ICasoDeUso` de `Aplicacion`, controladores, JSON en camelCase, OpenAPI, política CORS `FrontWeb` con `Cors:OrigenesPermitidos` (lista vacía no permite ningún origen), redirección HTTPS y HSTS fuera de desarrollo, `ForwardedHeaders`, `ConfiguracionValidacion`, manejadores de errores y autenticación; al arrancar aplica migraciones si `Seguridad:AplicarMigraciones` y ejecuta `InicializadorDatos`; expone `public partial class Program`.
- [X] T067 [P] Crear `src/Api/appsettings.json` y `src/Api/appsettings.Development.json` con la sección `Seguridad` y sus valores por defecto de la tabla de configuración de data-model.md, `Cors:OrigenesPermitidos` vacío y **sin** cadena de conexión ni contraseña inicial.

### Pruebas de Api (apoyo)

- [X] T068 Crear `tests/Api.Pruebas/Apoyo/FabricaApi.cs` (`WebApplicationFactory<Program>`): sustituye SQL Server por una conexión SQLite en memoria compartida, `TimeProvider` por `FakeTimeProvider`, configura la contraseña del administrador inicial, iteraciones de hash bajas y un origen CORS, y registra endpoints auxiliares de prueba (`/pruebas/opcion/{codigo}` con la política de esa opción y `/pruebas/error`) para ejercitar la autorización y el manejo de errores.
- [X] T069 Crear `tests/Api.Pruebas/Apoyo/DatosPrueba.cs`: atajos para crear usuarios, roles y asignaciones directamente en el contexto, crear sesiones directamente con `IGeneradorTokens` y devolver su token (sin pasar por el endpoint de inicio de sesión, para que las pruebas de US2–US4 no dependan de US1), dejar resuelto el cambio de contraseña pendiente del administrador cuando la prueba lo requiera, y leer los eventos de seguridad.
- [X] T070 [P] Crear `tests/Api.Pruebas/Apoyo/LectorContrato.cs` y `LectorContratoPruebas.cs` (research.md R15): lector de texto mínimo, sin librería YAML, que extrae de `specs/001-modulo-seguridad/contracts/api-seguridad.openapi.yaml` cada ruta, método HTTP, `x-opcion-menu` y `x-solo-sesion`; la prueba comprueba que lee las 15 operaciones del contrato.
- [X] T071 [P] Crear `tests/Api.Pruebas/Arquitectura/GrafoDeReferenciasPruebas.cs` (constitución I): lee los cuatro `.csproj` de `src/` y verifica que las referencias entre proyectos sean exactamente las permitidas.

**Checkpoint**: la solución compila, el catálogo y el administrador se siembran, y cualquier petición sin sesión válida se rechaza con 401. Ya se puede empezar cualquier historia.

---

## Phase 3: User Story 1 - Iniciar y cerrar sesión (Priority: P1) 🎯 MVP

**Goal**: una persona inicia sesión con usuario y contraseña, recibe una credencial y la invalida al cerrar sesión.

**Independent Test**: con el administrador inicial, iniciar sesión, usar la credencial en `POST /api/autenticacion/cerrar-sesion` (acepta) y reutilizarla (rechaza).

### Tests for US1

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T072 [P] [US1] Crear `tests/Aplicacion.Pruebas/Autenticacion/IniciarSesionPruebas.cs`: éxito entrega token y datos del usuario y solo guarda el hash (data-model.md `Sesion.HashToken`); usuario inexistente, contraseña incorrecta y usuario desactivado devuelven el mismo error `credenciales_invalidas` y verifican siempre un hash (research.md R4); eventos de éxito y de fallo; rehash cuando las iteraciones guardadas son menores.
- [X] T073 [P] [US1] Crear `tests/Aplicacion.Pruebas/Autenticacion/CerrarSesionPruebas.cs`: cierra la sesión con motivo `CierreVoluntario`, registra el evento y la sesión deja de validar.
- [X] T074 [P] [US1] Crear `tests/Api.Pruebas/Autenticacion/IniciarYCerrarSesionPruebas.cs`: escenarios 1–5 de US1 con `FakeTimeProvider` (vencimiento por inactividad), cuerpo y estado idénticos en los tres fallos, `Cache-Control: no-store` y token rechazado tras cerrar sesión.

### Implementation for US1

- [X] T075 [US1] Crear `src/Aplicacion/Autenticacion/IniciarSesion.cs` (FR-001, FR-002, FR-004): verificación de hash siempre (con `HashFicticio` si no hay usuario o está desactivado), creación de `Sesion` con data-model.md `Sesion.InicioUtc`, `Sesion.UltimaActividadUtc` y `Sesion.ExpiraUtc` (esta última calculada por `PoliticaSesion`), rehash si hace falta, `Usuario.DebeCambiarContrasena` en la respuesta y eventos `InicioSesion`.
- [X] T076 [US1] Crear `src/Aplicacion/Autenticacion/CerrarSesion.cs` (FR-003): cierra la sesión actual con `MotivoCierreSesion.CierreVoluntario` y registra `CierreSesion`.
- [X] T077 [P] [US1] Crear los DTO `SolicitudIniciarSesion`, `RespuestaIniciarSesion` y `UsuarioSesion` en `src/Api/Contratos/Autenticacion/` según los esquemas del mismo nombre de `contracts/api-seguridad.openapi.yaml`.
- [X] T078 [US1] Crear `src/Api/Controllers/AutenticacionController.cs` con `POST /api/autenticacion/iniciar-sesion` (`[AllowAnonymous]`, `Cache-Control: no-store`) y `POST /api/autenticacion/cerrar-sesion` (política `SesionCualquiera`).

**Checkpoint**: US1 completa y verificable sola; este es el MVP.

---

## Phase 4: User Story 2 - Menú personalizado y autorización por opción (Priority: P1)

**Goal**: cada persona ve solo las opciones del menú que tiene permitidas y cada operación exige permiso sobre su opción.

**Independent Test**: dos usuarios con permisos distintos (creados con `DatosPrueba`) obtienen menús distintos y solo uno ejecuta la operación protegida.

### Tests for US2

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T079 [P] [US2] Crear `tests/Dominio.Pruebas/Reglas/CalculoPermisosPruebas.cs`: unión de las opciones de varios roles sin repeticiones, usuario sin roles y rol sin opciones.
- [X] T080 [P] [US2] Crear `tests/Aplicacion.Pruebas/Menu/ObtenerMenuDeUsuarioPruebas.cs`: cero, uno y varios roles (SC-002) y reflejo inmediato de un cambio en las opciones de un rol.
- [X] T081 [P] [US2] Crear `tests/Api.Pruebas/Autorizacion/MenuPruebas.cs`: escenarios 1, 3, 4 y 5 de US2, incluido el menú con el mismo token tras cambiar el rol (SC-005) y 403 `cambio_contrasena_requerido` con el cambio pendiente.
- [X] T082 [P] [US2] Crear `tests/Api.Pruebas/Autorizacion/AutorizacionPorOpcionPruebas.cs`: con los endpoints auxiliares de `FabricaApi`, 200 con permiso, 403 sin permiso y sin cambios, 401 sin sesión, y evento `RechazoPorPermiso` con actor y objetivo.
- [X] T083 [P] [US2] Crear `tests/Api.Pruebas/Autorizacion/CoberturaAutorizacionPruebas.cs` (SC-001): recorre por reflexión todas las acciones de los controladores y falla si alguna no declara `[AllowAnonymous]` o una política, y verifica con `LectorContrato` que cada ruta con política de opción use la de `x-opcion-menu` del contrato.

### Implementation for US2

- [X] T084 [P] [US2] Crear `src/Dominio/Reglas/CalculoPermisos.cs` (FR-017): unión de las opciones de los roles de un usuario, sin repeticiones.
- [X] T085 [US2] Agregar a `IRepositorioUsuarios` (`src/Aplicacion/Abstracciones/`) y a `RepositorioUsuarios` (`src/Infraestructura/Persistencia/`) la consulta de un usuario con sus roles y las opciones de cada rol, y su doble en `tests/Aplicacion.Pruebas/Dobles/`.
- [X] T086 [US2] Crear `src/Aplicacion/Menu/ObtenerMenuDeUsuario.cs` (FR-018): devuelve las opciones permitidas con `CalculoPermisos`, calculadas en cada llamada.
- [X] T087 [US2] Crear `src/Api/Autenticacion/PoliticasOpcionMenu.cs`: registra una política `Opcion:<codigo>` por cada código de `OpcionesMenu.Todas` con un manejador que usa `ObtenerMenuDeUsuario` y exige contraseña vigente; conectarla en `src/Api/ExtensionesApi.cs`.
- [X] T088 [US2] Extender `src/Api/Middleware/ResultadoAutorizacion.cs` para registrar el evento `RechazoPorPermiso` con `RegistrarEventoSeguridad` ante cada 403 por falta de permiso.
- [X] T089 [US2] Crear `src/Api/Contratos/Menu/OpcionMenuRespuesta.cs` y `src/Api/Controllers/MenuController.cs` con `GET /api/menu` (política `SesionConContrasenaVigente`).

**Checkpoint**: US1 y US2 funcionan juntas y la autorización queda garantizada para operaciones futuras.

---

## Phase 5: User Story 3 - Administrar roles (Priority: P2)

**Goal**: quien tiene `Seguridad.Roles` da de alta, consulta y edita roles con las opciones que permiten.

**Independent Test**: con el administrador inicial, crear un rol, consultarlo, editar sus opciones y comprobar que persisten.

### Tests for US3

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T090 [P] [US3] Crear `tests/Aplicacion.Pruebas/Roles/AltaRolPruebas.cs` y `EditarRolPruebas.cs`: alta válida, nombre duplicado sin distinguir mayúsculas (data-model.md `Rol.NombreNormalizado`), opción fuera del catálogo o lista vacía (data-model.md `Rol.Opciones`), edición que aplica a los usuarios del rol, rechazo si deja sin administrador, y eventos.
- [X] T091 [P] [US3] Crear `tests/Aplicacion.Pruebas/Roles/ConsultaRolesPruebas.cs`: `ConsultarRol`, `ListarRoles` paginado, rol inexistente y `ListarOpcionesMenu`.
- [X] T092 [P] [US3] Crear `tests/Api.Pruebas/Roles/RolesPruebas.cs`: escenarios 1–5 de US3, códigos 201/200/400/404/409, 403 sin `Seguridad.Roles` y consulta del catálogo.

### Implementation for US3

- [X] T093 [US3] Agregar a `IRepositorioRoles` y a `RepositorioRoles` la comprobación de nombre existente y el listado paginado, y su doble en `tests/Aplicacion.Pruebas/Dobles/`.
- [X] T094 [US3] Crear `src/Aplicacion/Roles/RolDto.cs` (proyección de un rol con sus opciones), usada por todos los casos de uso de roles.
- [X] T095 [P] [US3] Crear `src/Aplicacion/Roles/AltaRol.cs` y `ConsultarRol.cs` (FR-011, FR-012, FR-014): validación del nombre y de las opciones, evento `AltaRol`.
- [X] T096 [P] [US3] Crear `src/Aplicacion/Roles/EditarRol.cs` y `ListarRoles.cs` (FR-013): edición dentro de `EjecutarEnTransaccionAsync` con `ProtectorAdministracion`, apoyándose en el token de concurrencia data-model.md `Rol.Version` de la base de datos (la solicitud no lleva versión; un choque devuelve `Conflicto`, 409), evento `EdicionRol`.
- [X] T097 [P] [US3] Crear `src/Aplicacion/Menu/ListarOpcionesMenu.cs` (FR-015): devuelve el catálogo completo.
- [X] T098 [P] [US3] Crear los DTO `SolicitudRol`, `Rol` y `PaginaRoles` en `src/Api/Contratos/Roles/` según `contracts/api-seguridad.openapi.yaml`.
- [X] T099 [US3] Crear `src/Api/Controllers/RolesController.cs` (`/api/roles` y `/api/roles/{id}`, política `Opcion:Seguridad.Roles`) y `src/Api/Controllers/OpcionesMenuController.cs` (`GET /api/opciones-menu`, misma política).

---

## Phase 6: User Story 4 - Administrar usuarios y asignar roles (Priority: P2)

**Goal**: quien tiene `Seguridad.Usuarios` da de alta, consulta, edita, desactiva y reactiva usuarios, les asigna roles y restablece contraseñas.

**Independent Test**: crear un usuario con dos roles, iniciar sesión con él y comprobar que su menú es la unión de ambos; desactivarlo y comprobar que ya no entra.

### Tests for US4

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T100 [P] [US4] Crear `tests/Aplicacion.Pruebas/Usuarios/AltaUsuarioPruebas.cs`: alta válida (activo, hash, cambio no pendiente), duplicado sin distinguir mayúsculas (data-model.md `Usuario.NombreUsuarioNormalizado`), formato de data-model.md `Usuario.NombreUsuario`, longitud de data-model.md `Usuario.NombreCompleto`, contraseña que incumple la política, roles inexistentes y eventos.
- [X] T101 [P] [US4] Crear `tests/Aplicacion.Pruebas/Usuarios/EditarUsuarioPruebas.cs`: edición del nombre completo, desactivar cierra todas las sesiones con `UsuarioDesactivado`, reactivar conserva roles y registra `ReactivacionUsuario`, rechazo de autodesactivación y del último administrador.
- [X] T102 [P] [US4] Crear `tests/Aplicacion.Pruebas/Usuarios/AsignarRolesYRestablecerPruebas.cs`: reemplazo del conjunto de roles, lista vacía, rol inexistente, rechazo si deja sin administrador, y restablecer contraseña (política, cambio pendiente, sesiones cerradas con `ContrasenaRestablecida`).
- [X] T103 [P] [US4] Crear `tests/Aplicacion.Pruebas/Usuarios/ConsultaUsuariosPruebas.cs`: `ConsultarUsuario`, `ListarUsuarios` paginado, usuario inexistente, y que `UsuarioDto` no tenga ninguna propiedad de contraseña ni de hash (FR-025).
- [X] T104 [P] [US4] Crear `tests/Api.Pruebas/Usuarios/UsuariosPruebas.cs`: escenarios 1–8 de US4, códigos 201/200/204/400/404/409, 403 sin `Seguridad.Usuarios`, menú de un usuario con dos roles y el token de un usuario desactivado rechazado; confirma que ninguna respuesta contiene la contraseña.

### Implementation for US4

- [X] T105 [US4] Agregar a `IRepositorioUsuarios`, `IRepositorioRoles`, `RepositorioUsuarios` y `RepositorioRoles` la obtención de varios roles por identificador, y sus dobles en `tests/Aplicacion.Pruebas/Dobles/`.
- [X] T106 [US4] Crear `src/Aplicacion/Usuarios/UsuarioDto.cs` (proyección de un usuario con sus roles, sin ningún dato de contraseña), usada por todos los casos de uso de usuarios.
- [X] T107 [P] [US4] Crear `src/Aplicacion/Usuarios/AltaUsuario.cs` (FR-005): valida con `ReglaNombreUsuario` y `PoliticaContrasena`, cita data-model.md `Usuario.NombreUsuario`, `Usuario.NombreCompleto` y `Usuario.CreadoUtc`, y registra `AltaUsuario`.
- [X] T108 [P] [US4] Crear `src/Aplicacion/Usuarios/ConsultarUsuario.cs` y `ListarUsuarios.cs` (FR-006).
- [X] T109 [P] [US4] Crear `src/Aplicacion/Usuarios/EditarUsuario.cs` (FR-007, FR-009, FR-010, FR-032): edita data-model.md `Usuario.NombreCompleto` y `Usuario.Activo` dentro de una transacción con `ProtectorAdministracion`, cierra las sesiones al desactivar y registra `EdicionUsuario`, `DesactivacionUsuario` o `ReactivacionUsuario`.
- [X] T110 [P] [US4] Crear `src/Aplicacion/Usuarios/AsignarRolesAUsuario.cs` (FR-016): reemplaza el conjunto de roles dentro de una transacción con `ProtectorAdministracion` y registra `AsignacionRoles`.
- [X] T111 [P] [US4] Crear `src/Aplicacion/Usuarios/RestablecerContrasena.cs` (FR-008): valida con `PoliticaContrasena`, establece la contraseña temporal con data-model.md `Usuario.DebeCambiarContrasena` en verdadero, cierra todas las sesiones y registra `RestablecimientoContrasena`.
- [X] T112 [P] [US4] Crear los DTO `Usuario`, `SolicitudAltaUsuario`, `SolicitudEditarUsuario`, `SolicitudAsignarRoles`, `SolicitudRestablecerContrasena` y `PaginaUsuarios` en `src/Api/Contratos/Usuarios/` según `contracts/api-seguridad.openapi.yaml`.
- [X] T113 [US4] Crear `src/Api/Controllers/UsuariosController.cs` con `/api/usuarios`, `/api/usuarios/{id}`, `/api/usuarios/{id}/roles` y `/api/usuarios/{id}/restablecer-contrasena`, todas con la política `Opcion:Seguridad.Usuarios`; `201` con `Location` en el alta.

---

## Phase 7: User Story 6 - Protección y trazabilidad de accesos (Priority: P2)

**Goal**: las credenciales quedan protegidas contra ataques comunes y cada evento de seguridad queda registrado.

**Independent Test**: cinco intentos fallidos bloquean la cuenta con respuesta genérica; los eventos quedan registrados sin secretos.

### Tests for US6

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T114 [P] [US6] Crear `tests/Aplicacion.Pruebas/Autenticacion/BloqueoPruebas.cs`: bloqueo al quinto fallo consecutivo, los intentos durante el bloqueo no cuentan ni lo extienden, rechazo con contraseña correcta, mismo error genérico, evento `Bloqueo`, desbloqueo automático a los 15 min y reinicio del contador al éxito.
- [X] T115 [P] [US6] Crear `tests/Api.Pruebas/Seguridad/BloqueoPruebas.cs`: SC-006 por HTTP con `FakeTimeProvider`; el cuerpo del 401 durante el bloqueo es idéntico al de una contraseña incorrecta (SC-007).
- [X] T116 [P] [US6] Crear `tests/Infraestructura.Pruebas/Persistencia/ConcurrenciaIntentosPruebas.cs`: dos intentos fallidos simultáneos sobre el mismo usuario dejan data-model.md `Usuario.IntentosFallidos` consistente gracias a `Usuario.Version`.
- [X] T117 [P] [US6] Crear `tests/Api.Pruebas/Seguridad/ErroresYCorsPruebas.cs`: cuerpos vacíos, incompletos, mal formados o de tipo incorrecto dan 400 con `codigo` `validacion` y `errores` por campo, sin cambios; el endpoint auxiliar `/pruebas/error` devuelve 500 genérico sin trazas; con `Origin` autorizado hay cabeceras CORS y con otro no; `OPTIONS` permite `Authorization` y `Content-Type`.
- [X] T118 [P] [US6] Crear `tests/Api.Pruebas/Seguridad/AuditoriaPruebas.cs` (SC-008, SC-007): ejecuta cada acción de data-model.md `EventoSeguridad.Accion` y comprueba un evento por acción con `EventoSeguridad.FechaUtc`, actor, acción y resultado; recorre eventos y respuestas buscando contraseñas, hashes y tokens, y el marcador `(formato inválido)` cuando el usuario presentado no cumple el formato.

### Implementation for US6

- [X] T119 [US6] Modificar `src/Aplicacion/Autenticacion/IniciarSesion.cs` (FR-027): aplicar `PoliticaBloqueo` mediante `Usuario.RegistrarIntentoFallido` y `Usuario.RegistrarInicioExitoso`, mantener el mismo error y el mismo coste de hash durante el bloqueo, registrar `Bloqueo`, y reintentar hasta tres veces ante `Conflicto` de data-model.md `Usuario.Version`.

---

## Phase 8: User Story 5 - Cambiar la propia contraseña (Priority: P3)

**Goal**: una persona con sesión cambia su propia contraseña, incluida la inicial del administrador.

**Independent Test**: cambiar la contraseña, cerrar sesión y comprobar que solo la nueva permite entrar.

### Tests for US5

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T120 [P] [US5] Crear `tests/Aplicacion.Pruebas/Autenticacion/CambiarContrasenaPruebas.cs`: cambio correcto (anula data-model.md `Usuario.DebeCambiarContrasena`), contraseña actual incorrecta (cuenta como fallo en data-model.md `Usuario.IntentosFallidos`; el quinto fallo bloquea la cuenta y registra `Bloqueo`), cuenta bloqueada (se rechaza sin verificar, con el mismo resultado), el éxito reinicia el contador, nueva que incumple la política o igual a la actual, cierre de las demás sesiones sin cerrar la actual (`ContrasenaCambiada`) y evento `CambioContrasena`.
- [X] T121 [P] [US5] Crear `tests/Api.Pruebas/Autenticacion/CambiarContrasenaPruebas.cs`: escenarios 1–5 de US5, incluido el administrador inicial que solo puede cambiar contraseña o cerrar sesión hasta cambiarla, que la contraseña anterior deja de funcionar y que cinco contraseñas actuales incorrectas bloquean después el inicio de sesión con el mismo 401 genérico.

### Implementation for US5

- [X] T122 [US5] Crear `src/Aplicacion/Autenticacion/CambiarContrasena.cs` (FR-021, FR-022): verifica la actual con tiempo constante (cada fallo aplica `Usuario.RegistrarIntentoFallido` con `PoliticaBloqueo` y, con la cuenta bloqueada, rechaza sin verificar con el mismo resultado; reintenta ante `Conflicto` como `IniciarSesion`), valida la nueva con `PoliticaContrasena`, actualiza data-model.md `Usuario.HashContrasena`, cierra las demás sesiones y registra `CambioContrasena`.
- [X] T123 [P] [US5] Crear `src/Api/Contratos/Autenticacion/SolicitudCambiarContrasena.cs` según el esquema del mismo nombre de `contracts/api-seguridad.openapi.yaml`.
- [X] T124 [US5] Crear `src/Api/Controllers/ContrasenaController.cs` con `POST /api/autenticacion/cambiar-contrasena` (ruta base `api/autenticacion`, política `SesionCualquiera`), en un archivo propio para no editar el controlador de US1.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Verificaciones transversales y cierre.

- [X] T125 [P] Crear `tests/Api.Pruebas/Contrato/ContratoOpenApiPruebas.cs`: compara, con `LectorContrato`, cada ruta y método HTTP de los endpoints `/api` con los de `specs/001-modulo-seguridad/contracts/api-seguridad.openapi.yaml` y falla ante diferencias en cualquier sentido.
- [X] T126 [P] Crear `tests/Api.Pruebas/Autorizacion/ProteccionPorOperacionPruebas.cs` (SC-001): prueba con datos que recorre con `LectorContrato` las 15 operaciones del contrato; sin token responde 401 en todas salvo el inicio de sesión; con un usuario sin permiso responde 403 y sin cambios en las que declaran `x-opcion-menu`; con el cambio de contraseña pendiente responde 403 `cambio_contrasena_requerido` en todas salvo cerrar sesión y cambiar contraseña.
- [X] T127 [P] Actualizar `specs/001-modulo-seguridad/contracts/api-seguridad.openapi.yaml`: ampliar la respuesta `Conflicto` con los choques de concurrencia de `Rol.Version` y `Usuario.Version` (research.md R14) y aclarar que `cambiar-contrasena` responde 400 `validacion` ante una contraseña actual incorrecta o cuenta bloqueada.
- [X] T128 [P] Crear `README.md` en la raíz: requisitos, `dotnet build`, `dotnet test` (sin base de datos), configuración con `dotnet user-secrets` y variables de entorno (sin valores de ejemplo reales) y cómo ejecutar la API.
- [X] T129 Revisar `src/` y `tests/` contra la constitución V: nombres del dominio en español, sin código muerto ni comentarios obvios; eliminar lo sobrante.
- [X] T130 Buscar en `src/`, `tests/` y los `appsettings*.json` contraseñas, hashes o tokens fijos, y registros (`ILogger`) que reciban contraseñas o tokens; corregir lo que aparezca (FR-024, FR-025).
- [X] T131 Medir con las iteraciones de hash por defecto (600 000) que el inicio de sesión y la consulta del menú tardan menos de 2 s en condiciones normales (SC-003) y anotar el resultado en `specs/001-modulo-seguridad/quickstart.md`.
- [ ] T132 Añadir a `specs/001-modulo-seguridad/quickstart.md` el escenario 19 (dos desactivaciones o retiradas de roles simultáneas de los dos últimos administradores deben dejar al menos uno activo; SC-009, research.md R9) y ejecutar los 19 escenarios contra una API con SQL Server, registrando cualquier diferencia. _Hecho: escenario 19 y medición de SC-003 en quickstart.md. Pendiente manual: ejecutar los 19 escenarios contra SQL Server; no se autorizó crear la base de datos. Pasos en quickstart.md, sección 5._
- [X] T133 Ejecutar `dotnet build` y `dotnet test` desde la raíz, sin servidor de base de datos disponible, y comprobar que ambos pasan (puertas de calidad de la constitución).

---

## Phase 10: Cambio RF9 · Foundational (bloquea US7)

**Purpose**: dominio, configuración, persistencia y apoyo de pruebas que necesitan los dos incrementos de US7, aplicados sobre el código ya implementado (plan.md, sección «Cambio RF9»). Al terminar, `dotnet build` y `dotnet test` siguen en verde y el comportamiento observable no cambia: aún no se evalúa la caducidad ni se rechazan contraseñas recientes (el historial ya se escribe y se poda, sin efecto visible).

**⚠️ CRITICAL**: US7 no puede empezar hasta completar esta fase.

### Pruebas de Dominio

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T134 [P] Crear `tests/Dominio.Pruebas/Reglas/PoliticaVigenciaContrasenaPruebas.cs` (FR-033, research.md R16): una contraseña no está caducada en el instante exacto `data-model.md` `Usuario.ContrasenaCambiadaUtc` + vigencia y sí un instante después; la vigencia sale de la configuración y un valor menor que 1 día se rechaza al construir la regla.
- [X] T135 [P] Crear `tests/Dominio.Pruebas/Reglas/PoliticaHistorialContrasenaPruebas.cs` (FR-037, research.md R18): los recientes son la contraseña actual más las `Cantidad - 1` anteriores más nuevas de `data-model.md` `Usuario.HistorialContrasenas` (con `Cantidad` = 1 solo la actual; con menos anteriores que `Cantidad - 1`, todas); `EsReutilizada` evalúa el predicado recibido sobre esos hashes; la poda descarta las más antiguas hasta dejar `Cantidad - 1`; una `Cantidad` menor que 1 se rechaza.
- [X] T136 [P] Modificar `tests/Dominio.Pruebas/Entidades/UsuarioPruebas.cs`: `Usuario.Crear` fija `Usuario.ContrasenaCambiadaUtc` con la hora recibida; `EstablecerContrasena` mueve el hash actual a `Usuario.HistorialContrasenas`, poda, actualiza la fecha y el indicador `Usuario.DebeCambiarContrasena`; `RenovarHash` sustituye el hash sin tocar fecha ni historial; `Usuario.TieneCambioPendiente` es verdadero con el indicador `Usuario.DebeCambiarContrasena`, con la contraseña caducada o con ambas, y falso en otro caso, mientras que `Usuario.ContrasenaCaducada` solo refleja la caducidad; con ambas causas, un único `EstablecerContrasena` con `exigirCambio: false` deja las dos en falso (research.md R17); actualizar la prueba existente que llama a `EstablecerContrasena` con la firma anterior.

### Dominio

- [X] T137 [P] Crear `src/Dominio/Entidades/ContrasenaHistorica.cs` según data-model.md `ContrasenaHistorica.Id`, `ContrasenaHistorica.UsuarioId`, `ContrasenaHistorica.HashContrasena` y `ContrasenaHistorica.EstablecidaUtc`.
- [X] T138 [P] Crear `src/Dominio/Reglas/PoliticaVigenciaContrasena.cs`: `HaCaducado(contrasenaCambiadaUtc, ahoraUtc)` con la condición estricta `ahora > cambiada + vigencia`; valida la vigencia en el constructor (research.md R16, R22).
- [X] T139 [P] Crear `src/Dominio/Reglas/PoliticaHistorialContrasena.cs`: selecciona los recientes, decide la poda y expone `EsReutilizada(hashes, coincide)` con un predicado, de modo que `Dominio` no conozca al hasheador (research.md R18, constitución II); valida `Cantidad` en el constructor.
- [X] T140 Modificar `src/Dominio/Entidades/Usuario.cs` (depende de T137, T138 y T139): añadir `ContrasenaCambiadaUtc` y `HistorialContrasenas` según data-model.md `Usuario.ContrasenaCambiadaUtc` y `Usuario.HistorialContrasenas`; `Crear` fija la fecha con la hora recibida; `EstablecerContrasena(hash, exigirCambio, ahoraUtc, politicaHistorial)` mueve el hash actual al historial, poda y fija la fecha; nuevo `RenovarHash(hash)` para el rehash de research.md R3, que no es un cambio de contraseña; `ContrasenaCaducada(PoliticaVigenciaContrasena, ahoraUtc)` y `TieneCambioPendiente(PoliticaVigenciaContrasena, ahoraUtc)` (indicador `Usuario.DebeCambiarContrasena` o caducidad), que son la única fuente de este cálculo para `Aplicacion` y `Api` (constitución II, research.md R17).
- [X] T141 [P] Modificar `src/Dominio/Entidades/AccionSeguridad.cs`: añadir `CaducidadContrasena` (data-model.md `EventoSeguridad.Accion`).

### Aplicación: base

- [X] T142 [P] Modificar `src/Aplicacion/Comun/OpcionesSeguridad.cs` (depende de T138 y T139): clases `OpcionesVigenciaContrasena` (`Dias`, 90) y `OpcionesHistorialContrasena` (`Cantidad`, 5), propiedades `VigenciaContrasena` y `HistorialContrasena`, y fábricas `CrearPoliticaVigenciaContrasena()` y `CrearPoliticaHistorialContrasena()` (data-model.md, sección «Configuración»).
- [X] T143 [P] Modificar `src/Aplicacion/Abstracciones/IRepositorioUsuarios.cs`: añadir `ObtenerConHistorialContrasenasAsync(Guid id)` (research.md R20).

### Pruebas de Infraestructura

> Escribir primero y comprobar que fallan antes de implementar.

- [X] T144 [P] Crear `tests/Infraestructura.Pruebas/Persistencia/HistorialContrasenasPruebas.cs` (SQLite en memoria): `Usuario.ContrasenaCambiadaUtc` obligatorio y persistido; las filas de `ContrasenaHistorica` se guardan con `ContrasenaHistorica.HashContrasena` dentro del máximo de longitud; `ObtenerConHistorialContrasenasAsync` carga el historial y `ObtenerPorIdAsync` no lo carga (research.md R20); la poda persiste dejando `Cantidad - 1` filas.

### Infraestructura

- [X] T145 [P] Crear `src/Infraestructura/Persistencia/Configuraciones/ContrasenaHistoricaConfiguracion.cs`: tabla `ContrasenasHistoricas`, restricciones de `ContrasenaHistorica.HashContrasena` e índice compuesto sobre `ContrasenaHistorica.UsuarioId` y `ContrasenaHistorica.EstablecidaUtc` (data-model.md).
- [X] T146 Modificar `src/Infraestructura/Persistencia/Configuraciones/UsuarioConfiguracion.cs` (mapeo de `Usuario.ContrasenaCambiadaUtc` como obligatorio y relación con `Usuario.HistorialContrasenas`, según data-model.md `Usuario.ContrasenaCambiadaUtc` y `Usuario.HistorialContrasenas`) y `src/Infraestructura/Persistencia/SeguridadDbContext.cs` (`DbSet<ContrasenaHistorica>`); depende de T140 y T145.
- [X] T147 Modificar `src/Infraestructura/Persistencia/RepositorioUsuarios.cs`: implementar `ObtenerConHistorialContrasenasAsync` incluyendo el historial (depende de T143 y T146).
- [X] T148 Crear la migración `RF9_VigenciaHistorialContrasenas` en `src/Infraestructura/Persistencia/Migraciones/` con `dotnet ef migrations add` (la fábrica de diseño ya existe) y ajustarla a mano según research.md R21: añadir `ContrasenaCambiadaUtc` con nulos permitidos, rellenarla en los usuarios existentes con `SYSUTCDATETIME()`, declararla obligatoria (data-model.md `Usuario.ContrasenaCambiadaUtc`) y crear `ContrasenasHistoricas` vacía con las columnas de data-model.md `ContrasenaHistorica.Id`, `ContrasenaHistorica.UsuarioId`, `ContrasenaHistorica.HashContrasena` y `ContrasenaHistorica.EstablecidaUtc`; actualizar el *snapshot* y comprobar `Up` y `Down` (FR-040). Depende de T146.

### Api: configuración

- [X] T149 [P] Modificar `src/Api/appsettings.json` (`Seguridad:VigenciaContrasena:Dias` = 90 y `Seguridad:HistorialContrasena:Cantidad` = 5) y `src/Api/ExtensionesApi.cs` (registrar como *singleton* las dos políticas nuevas, igual que las existentes); depende de T142.

### Adaptación de lo existente para que compile

- [X] T150 Modificar `src/Aplicacion/Autenticacion/IniciarSesion.cs`: el rehash de research.md R3 pasa a usar `Usuario.RenovarHash` en lugar de `EstablecerContrasena` (no debe reiniciar la vigencia ni llenar el historial). Depende de T140.
- [X] T151 Modificar `src/Aplicacion/Autenticacion/CambiarContrasena.cs` y `src/Aplicacion/Usuarios/RestablecerContrasena.cs`: inyectar `PoliticaHistorialContrasena`, cargar al usuario con `ObtenerConHistorialContrasenasAsync` (en lugar de `ObtenerPorIdAsync`) y pasar la hora y la política a `Usuario.EstablecerContrasena`, de modo que desde ya la contraseña anterior pasa a `Usuario.HistorialContrasenas` y se poda. Sin cambiar todavía las verificaciones (el rechazo por reutilización es US7, incremento B). Depende de T140, T142, T143 y T147.
- [X] T152 Modificar en `tests/Aplicacion.Pruebas/` los dobles y las pruebas que se rompen con las firmas nuevas: `Dobles/RepositoriosEnMemoria.cs` (implementar `ObtenerConHistorialContrasenasAsync`), `Dobles/EscenarioPrueba.cs` (propiedades `PoliticaVigenciaContrasena` y `PoliticaHistorialContrasena` y un parámetro opcional de `CrearUsuario` para la fecha de la contraseña), y solo las pruebas que rompen T150 y T151: `Autenticacion/IniciarSesionPruebas.cs` (la llamada a `EstablecerContrasena` de la línea 154), `Autenticacion/CambiarContrasenaPruebas.cs` (`Caso()` construye `CambiarContrasena`) y `Usuarios/AsignarRolesYRestablecerPruebas.cs` (`Restablecer()` construye `RestablecerContrasena`). `BloqueoPruebas.cs`, `CerrarSesionPruebas.cs` y `EditarUsuarioPruebas.cs` no se tocan aquí: construyen `IniciarSesion` o `ValidarSesion`, cuyos constructores cambian en T162 y T163, y se actualizan en T156 y T157. Añadir además la prueba de que un cambio de contraseña exitoso, propio o por restablecimiento, actualiza `Usuario.ContrasenaCambiadaUtc`, mueve la anterior a `Usuario.HistorialContrasenas` y deja como máximo `Cantidad - 1` anteriores (comportamiento de T151). Depende de T142, T143, T147, T150 y T151.
- [X] T153 Modificar `tests/Api.Pruebas/Apoyo/DatosPrueba.cs` (la llamada a `EstablecerContrasena` de `ResolverCambioPendienteDelAdministradorAsync`) para la firma nueva. Depende de T140.
- [X] T154 Ejecutar `dotnet build` y `dotnet test` desde la raíz, sin servidor de base de datos, y comprobar que pasan todas las pruebas anteriores y las de T134 a T136 y T144 (**checkpoint de la fase**). _Hecho: 88 + 138 + 49 pruebas verdes en Dominio, Aplicacion e Infraestructura; en Api solo falla `AuditoriaPruebas`, que recorre todas las acciones y falla a propósito hasta T160 por la acción nueva `CaducidadContrasena`._

---

## Phase 11: User Story 7 - Vigencia e historial de contraseñas (Priority: P2)

**Goal**: las contraseñas caducan periódicamente y, al caducar, el usuario debe cambiarla antes de seguir usando el sistema; no se pueden reutilizar las contraseñas recientes.

**Independent Test**: con un usuario cuya contraseña ya caducó, iniciar sesión y comprobar que solo puede cambiar la contraseña o cerrar sesión; proponer una contraseña reciente (se rechaza) y una nueva válida (se acepta); comprobar que después opera con normalidad. Cubre quickstart.md, escenarios 20 a 28.

US7 se entrega en dos incrementos independientes: **A. Vigencia** (escenarios 1 a 4 y 8 de US7; SC-011, SC-013) y **B. Historial** (escenarios 5 a 7; SC-012). El incremento B puede entregarse sin A y viceversa; ambos necesitan la Fase 10.

### Tests for US7 · incremento A (vigencia)

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T155 [US7] Modificar `tests/Api.Pruebas/Apoyo/DatosPrueba.cs`: `CrearUsuarioAsync` acepta un instante opcional para crear al usuario con una contraseña antigua (`Usuario.Crear` recibe la hora), de modo que se pueda caducar sin avanzar el reloj más allá de la vida de la sesión. Ampliar también `tests/Api.Pruebas/Apoyo/LectorContrato.cs` (y su prueba `tests/Api.Pruebas/Apoyo/LectorContratoPruebas.cs`) para leer las propiedades de un esquema y los valores `enum` de `ProblemDetails.codigo` del contrato.
- [X] T156 [P] [US7] Modificar `tests/Aplicacion.Pruebas/Autenticacion/IniciarSesionPruebas.cs` (`Caso()`) y `tests/Aplicacion.Pruebas/Autenticacion/BloqueoPruebas.cs` (construcción de `IniciarSesion`), que ganan `PoliticaVigenciaContrasena` en T162 (US7 escenarios 1 y 8, FR-034, FR-035): con la contraseña caducada el inicio de sesión se acepta, `SesionIniciada` marca el cambio obligatorio y la caducidad, y se registra `CaducidadContrasena`; en el límite exacto no está caducada; una contraseña incorrecta sobre un usuario caducado devuelve el mismo error genérico y no registra caducidad; el rehash no cambia `Usuario.ContrasenaCambiadaUtc`.
- [X] T157 [P] [US7] Modificar `tests/Aplicacion.Pruebas/Autenticacion/ValidarSesionPruebas.cs` y las construcciones de `ValidarSesion` de `tests/Aplicacion.Pruebas/Autenticacion/CerrarSesionPruebas.cs` (línea 28) y `tests/Aplicacion.Pruebas/Usuarios/EditarUsuarioPruebas.cs` (línea 63), que ganan `PoliticaVigenciaContrasena` en T163 (US7 escenario 4): `SesionAutenticada` refleja la caducidad en cada petición, incluida la de una sesión abierta cuya contraseña caduca después (avanzando el reloj dentro de la inactividad permitida); `DebeCambiarContrasena` es verdadero con el indicador `Usuario.DebeCambiarContrasena`, con la caducidad o con ambos (`Usuario.TieneCambioPendiente`) y `ContrasenaCaducada` solo con la caducidad.
- [X] T158 [P] [US7] Crear `tests/Api.Pruebas/Autenticacion/VigenciaContrasenaPruebas.cs` (US7 escenarios 1 a 4 y 8, SC-011, SC-013): el inicio de sesión da 200 con `debeCambiarContrasena` y `contrasenaCaducada` en `true`; menú y operación con opción responden 403 `contrasena_caducada`; con solo el indicador de cambio pendiente (contraseña inicial o temporal) responden 403 `cambio_contrasena_requerido`; con ambas causas, 403 `contrasena_caducada`, y un único cambio de contraseña las resuelve; cerrar sesión y cambiar contraseña funcionan; tras cambiarla el mismo token usa el menú con 200 y el siguiente inicio de sesión trae `contrasenaCaducada: false`; caducidad en sesión abierta; el único administrador con la contraseña caducada puede cambiarla y operar; un usuario reactivado con la contraseña caducada debe cambiarla; un inicio de sesión fallido no revela la caducidad; los campos de la respuesta de inicio de sesión y el código `contrasena_caducada` coinciden con el esquema `UsuarioSesion` y el `enum` de `ProblemDetails.codigo` de `contracts/api-seguridad.openapi.yaml`, leídos con el lector ampliado en T155.
- [X] T159 [P] [US7] Modificar `tests/Api.Pruebas/Autorizacion/ProteccionPorOperacionPruebas.cs` (SC-001): añadir la variante con la contraseña caducada, que responde 403 `contrasena_caducada` en todas las operaciones salvo cerrar sesión y cambiar contraseña.
- [X] T160 [P] [US7] Modificar `tests/Api.Pruebas/Seguridad/AuditoriaPruebas.cs` (SC-008): la prueba que recorre todas las acciones de data-model.md `EventoSeguridad.Accion` debe provocar y comprobar también `CaducidadContrasena`, y verificar que ningún evento nuevo contiene contraseñas ni hashes.

### Implementation for US7 · incremento A (vigencia)

- [X] T161 [US7] Modificar `src/Aplicacion/Comun/Error.cs`: añadir `ContrasenaCaducada()` (403, código `contrasena_caducada`, «Su contraseña caducó; debe cambiarla antes de continuar.»).
- [X] T162 [US7] Modificar `src/Aplicacion/Autenticacion/IniciarSesion.cs` (FR-034, FR-035, research.md R17 y R22): inyectar `PoliticaVigenciaContrasena`; evaluar la caducidad solo después de verificar el hash con éxito; `SesionIniciada` gana `ContrasenaCaducada` y `DebeCambiarContrasena` pasa a ser `Usuario.TieneCambioPendiente` y `ContrasenaCaducada` es `Usuario.ContrasenaCaducada`, sin recalcular la regla aquí; registrar `CaducidadContrasena` (resultado `Rechazado`, detalle `sesión limitada: contraseña caducada`) en la misma transacción.
- [X] T163 [US7] Modificar `src/Aplicacion/Autenticacion/ValidarSesion.cs` (research.md R16): inyectar `PoliticaVigenciaContrasena` y hacer que `SesionAutenticada.DebeCambiarContrasena` sea `Usuario.TieneCambioPendiente` (igual que en `SesionIniciada`: restricción activa por cualquier causa) y añadir `ContrasenaCaducada` como `Usuario.ContrasenaCaducada`, ambos calculados en cada petición con el usuario ya cargado; `UsuarioDto` y su indicador `debeCambiarContrasena` no cambian.
- [X] T164 [P] [US7] Modificar `src/Api/Autenticacion/ReclamosSesion.cs` (reclamo `contrasena_caducada` y extensión `TieneContrasenaCaducada`) y `src/Api/Autenticacion/AutenticacionTokenOpaco.cs` (emitir el reclamo desde `SesionAutenticada`); el reclamo existente `debe_cambiar_contrasena` pasa a significar «restricción activa por cualquier causa» y `contrasena_caducada` indica la causa.
- [X] T165 [US7] Modificar `src/Api/Autenticacion/PoliticasBase.cs` (motivo `contrasena_caducada`; `ContrasenaVigenteHandler` solo lee los reclamos, sin recalcular reglas: con `debe_cambiar_contrasena` activo falla con el motivo `contrasena_caducada` si ese reclamo también lo está y con `cambio_contrasena_requerido` en otro caso) y `src/Api/Middleware/ResultadoAutorizacion.cs` (traducirlo a `Error.ContrasenaCaducada()` sin registrar un rechazo por permiso, igual que el cambio pendiente). Depende de T161 y T164.
- [X] T166 [P] [US7] Modificar `src/Api/Contratos/Autenticacion/ContratosAutenticacion.cs` (`UsuarioSesion` gana `ContrasenaCaducada`) y `src/Api/Controllers/AutenticacionController.cs` (rellenarlo desde `SesionIniciada`), según el esquema `UsuarioSesion` de `contracts/api-seguridad.openapi.yaml`. Depende de T162.
- [X] T167 [US7] Ejecutar `dotnet build` y `dotnet test` y comprobar que pasan las pruebas T156 a T160 (**checkpoint del incremento A**: quickstart.md, escenarios 20 a 22, 26 y 27).

### Tests for US7 · incremento B (historial)

> Escribir estas pruebas primero y comprobar que fallan antes de implementar.

- [X] T168 [P] [US7] Modificar `tests/Aplicacion.Pruebas/Autenticacion/CambiarContrasenaPruebas.cs` (US7 escenarios 5 y 6, FR-037, FR-038): rechaza la actual (mensaje nuevo en lugar de «distinta de la actual») y cada una de las `Cantidad - 1` anteriores; acepta una que salió del conjunto; el rechazo no cambia la contraseña ni cuenta en `Usuario.IntentosFallidos`, y repetirlo más de cinco veces no bloquea; con la contraseña actual incorrecta y una nueva reciente el error es solo el de `contrasenaActual` y cuenta como fallo; el rechazo guarda el evento `CambioContrasena` con resultado `Rechazado` y detalle `contraseña reciente`; con `Cantidad` = 1 solo se rechaza la actual.
- [X] T169 [P] [US7] Modificar `tests/Aplicacion.Pruebas/Usuarios/AsignarRolesYRestablecerPruebas.cs` (US7 escenario 7): `RestablecerContrasena` rechaza una contraseña temporal reciente con el error en `contrasenaTemporal`; una aceptada activa `Usuario.DebeCambiarContrasena` (la actualización de la fecha y del historial ya se prueba en T152).
- [X] T170 [P] [US7] Crear `tests/Api.Pruebas/Autenticacion/HistorialContrasenaPruebas.cs` (US7 escenarios 5 a 7, SC-012, FR-039): 400 `validacion` en `contrasenaNueva` y en `contrasenaTemporal`; sin bloqueo tras rechazos repetidos; aceptación de una contraseña fuera del conjunto reciente; ninguna respuesta de usuarios ni de errores contiene contraseñas, hashes ni historial; el historial se conserva al desactivar y reactivar al usuario: tras reactivarlo sigue rechazando sus contraseñas recientes (FR-039).
- [X] T171 [P] [US7] Modificar `tests/Api.Pruebas/Autenticacion/CambiarContrasenaPruebas.cs`: actualizar la comprobación de «igual a la actual» al mensaje y al campo nuevos.

### Implementation for US7 · incremento B (historial)

- [X] T172 [US7] Modificar `src/Aplicacion/Autenticacion/CambiarContrasena.cs` (FR-037, FR-038, research.md R19): el usuario ya se carga con el historial desde T151; mantener el orden bloqueo, contraseña actual, política y, al final, historial con `PoliticaHistorialContrasena.EsReutilizada` y `IHasheadorContrasena.Verificar`; eliminar la comprobación suelta de «distinta de la actual»; el rechazo por reutilización no llama a `RegistrarIntentoFallido`, guarda el evento `CambioContrasena` antes de responder y devuelve 400 en `contrasenaNueva`.
- [X] T173 [US7] Modificar `src/Aplicacion/Usuarios/RestablecerContrasena.cs` (FR-037, research.md R20): (el usuario ya se carga con el historial desde T151) rechazar una contraseña temporal reciente con 400 en `contrasenaTemporal`.
- [X] T174 [US7] Ejecutar `dotnet build` y `dotnet test` y comprobar que pasan las pruebas T168 a T171 (**checkpoint del incremento B** y de US7: quickstart.md, escenarios 20 a 28).

---

## Phase 12: Cambio RF9 · Polish & Cross-Cutting Concerns

**Purpose**: documentación, revisión transversal y cierre del cambio.

- [X] T175 [P] Modificar `README.md` en la raíz: añadir las claves `Seguridad:VigenciaContrasena:Dias` y `Seguridad:HistorialContrasena:Cantidad` con sus valores por defecto y una nota sobre la migración `RF9_VigenciaHistorialContrasenas` (los usuarios existentes empiezan su vigencia al aplicarla).
- [X] T176 [P] Modificar `RESUMEN.md` en la raíz: reflejar RF9 en las decisiones de diseño y en los supuestos (caducidad calculada, acceso limitado con contraseña caducada, historial de hashes, cifras por defecto, usuarios existentes), conforme a research.md R16 a R22.
- [X] T177 Revisar los archivos tocados por RF9 contra la constitución V: nombres en español, sin código muerto (por ejemplo, que no quede la comprobación suelta de «distinta de la actual» ni parámetros sin uso) y sin comentarios obvios; las reglas nuevas solo en `src/Dominio/Reglas/` (constitución II).
- [X] T178 Buscar en `src/`, `tests/` y los `appsettings*.json` contraseñas, hashes o tokens fijos nuevos y registros (`ILogger`) que reciban contraseñas o hashes del historial; comprobar que `ContrasenaHistorica` no aparece en ningún DTO, respuesta ni mensaje (FR-025, FR-039).
- [X] T179 Medir con las iteraciones de hash por defecto (600 000) el cambio de contraseña con 5 recientes (hasta 5 verificaciones, research.md R18) y anotar el resultado en `specs/001-modulo-seguridad/quickstart.md`, sección 4; confirmar que el inicio de sesión y el menú no cambian de coste (SC-003).
- [ ] T180 Ejecutar a mano el escenario 29 de `specs/001-modulo-seguridad/quickstart.md` (migración sobre usuarios existentes: todos con la fecha de la migración, ninguno caduca de inmediato, historial vacío) contra una API con SQL Server y registrar cualquier diferencia en la sección 5. No hay prueba automática posible: SQLite no tiene `SYSUTCDATETIME()` (research.md R21). _Pendiente manual, como T132: requiere crear una base de datos._
- [X] T181 Ejecutar `dotnet build` y `dotnet test` desde la raíz, sin servidor de base de datos disponible, y comprobar que ambos pasan, incluida `ContratoOpenApiPruebas` contra el contrato 1.1.0 (puertas de calidad de la constitución).

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Fase 1)**: sin dependencias; puede empezar de inmediato.
- **Foundational (Fase 2)**: depende de Setup y **bloquea** todas las historias.
- **User Stories (Fases 3–8)**: dependen de la Fase 2. Se implementan en orden de prioridad: US1, US2, US3, US4, US6, US5.
- **Polish (Fase 9)**: depende de las historias que se vayan a entregar.
- **RF9 (Fases 10 a 12)**: se aplican después de la Fase 9, sobre el módulo completo. La Fase 10 bloquea US7; US7 (Fase 11) tiene dos incrementos independientes (A y B) que dependen de la Fase 10; la Fase 12 depende de US7.

### User Story Dependencies

- **US1 (P1)**: tras la Fase 2; no depende de otras historias.
- **US2 (P1)**: tras la Fase 2; no depende de US1 ni de US3/US4, porque `DatosPrueba` crea usuarios, roles y sesiones directamente sin usar el endpoint de inicio de sesión. Comparte `ExtensionesApi.cs` y `ResultadoAutorizacion.cs` con la Fase 2.
- **US3 (P2)**: tras la Fase 2; usa `ProtectorAdministracion` (ya en la Fase 2) y las políticas por opción de US2 (`T087`), por lo que conviene terminar US2 antes.
- **US4 (P2)**: igual que US3; además usa `Rol` y `IRepositorioRoles` de la Fase 2. Puede ir en paralelo con US3 si se coordinan las ediciones de las interfaces de repositorio (`T105` y `T093`).
- **US6 (P2)**: modifica `IniciarSesion.cs` de US1 (`T075`), así que depende de US1.
- **US5 (P3)**: depende de US1 (sus pruebas verifican el nuevo acceso con el inicio de sesión) y de US6 (comprueba que los fallos de contraseña actual bloquean el inicio de sesión). Su endpoint está en `ContrasenaController`, un archivo propio.

### Dependencias de US7 (RF9)

- **Incremento A (vigencia, T155 a T167)**: tras la Fase 10. T162 y T163 usan `Usuario.TieneCambioPendiente` (T140) y `OpcionesSeguridad` (T142); T165 depende de T161 y T164; T166 depende de T162; T158 usa el lector ampliado en T155. T156 y T157 actualizan en las pruebas las construcciones de `IniciarSesion` y `ValidarSesion` antes de que T162 y T163 cambien sus constructores.
- **Incremento B (historial, T168 a T174)**: tras la Fase 10; no depende de A. T172 y T173 usan `PoliticaHistorialContrasena` (T139); la carga del historial ya la hace T151.
- **Archivos compartidos entre A y B**: `IniciarSesionPruebas.cs` y `CambiarContrasenaPruebas.cs` se editan en las dos fases de RF9 con tareas distintas; si se hacen en paralelo hay que coordinar las ediciones.
- **Dentro de la Fase 10**: T140 depende de T137, T138 y T139; T146 de T140 y T145; T147 de T143 y T146; T148 de T146; T151 de T140, T142, T143 y T147; T152 de T142, T143, T147, T150 y T151; el *checkpoint* T154 va al final.

### Within Each User Story

- Las pruebas se escriben primero y deben fallar.
- Entidades y reglas (Fase 2) → casos de uso (`Aplicacion`) → DTO → controlador.
- Las tareas que modifican un archivo creado antes (`T119`, `T088`, `T093`) no son [P].

### Parallel Opportunities

- Fase 1: las tareas `[P]` de `.props`, `.csproj` pueden ir juntas; `T012` va al final.
- Fase 2: las reglas y entidades del dominio (excepto `T019` y `T020`, que se referencian entre sí) en paralelo con las interfaces de `Aplicacion`; las pruebas de cada capa en paralelo entre sí.
- Tras la Fase 2, US1 y US2 pueden avanzar en paralelo; US3 y US4 después de US2; US6 después de US1; US5 después de US6.
- RF9, Fase 10: T134 a T139, T141, T143, T144 y T145 son `[P]` entre sí (archivos distintos). Tras ella, los incrementos A y B de US7 pueden avanzar en paralelo.
- Dentro de cada historia, todas las pruebas `[P]` y todos los casos de uso `[P]` (archivos distintos).

---

## Parallel Example: User Story 1

```bash
# Pruebas de US1 juntas:
Task: "T072 IniciarSesionPruebas en tests/Aplicacion.Pruebas/Autenticacion/"
Task: "T073 CerrarSesionPruebas en tests/Aplicacion.Pruebas/Autenticacion/"
Task: "T074 IniciarYCerrarSesionPruebas en tests/Api.Pruebas/Autenticacion/"

# Luego los DTO en paralelo con los casos de uso:
Task: "T077 DTO de autenticación en src/Api/Contratos/Autenticacion/"
```

---

## Parallel Example: US7 (RF9)

```bash
# Fase 10, pruebas y reglas de Dominio juntas:
Task: "T134 PoliticaVigenciaContrasenaPruebas en tests/Dominio.Pruebas/Reglas/"
Task: "T135 PoliticaHistorialContrasenaPruebas en tests/Dominio.Pruebas/Reglas/"
Task: "T137 ContrasenaHistorica en src/Dominio/Entidades/"
Task: "T138 PoliticaVigenciaContrasena en src/Dominio/Reglas/"

# Incrementos A y B en paralelo, tras la Fase 10:
Task: "T158 VigenciaContrasenaPruebas en tests/Api.Pruebas/Autenticacion/"
Task: "T170 HistorialContrasenaPruebas en tests/Api.Pruebas/Autenticacion/"
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Fase 1: Setup.
2. Fase 2: Foundational (bloquea todo).
3. Fase 3: US1.
4. **Detenerse y validar**: iniciar y cerrar sesión con el administrador sembrado; `dotnet build` y `dotnet test` en verde.

### Incremental Delivery

1. Setup + Foundational → base lista.
2. US1 → MVP (acceso identificado).
3. US2 → el acceso se restringe por opción de menú (cierra el núcleo de seguridad).
4. US3 y US4 → administración de roles y usuarios.
5. US6 → bloqueo y trazabilidad completos.
6. US5 → cambio de contraseña propio.
7. Polish.
8. **Cambio RF9**: Fase 10 (base) → US7 incremento A (vigencia: mayor riesgo de seguridad y lo que el usuario nota) → incremento B (historial) → Fase 12.

### Estrategia del cambio RF9

1. Fase 10: dejar el código preparado sin cambiar el comportamiento visible; el *checkpoint* T154 debe terminar en verde antes de seguir.
2. Incremento A: **detenerse y validar** con quickstart.md, escenarios 20 a 22, 26 y 27 (contraseña caducada: sesión limitada y cambio obligatorio).
3. Incremento B: **detenerse y validar** con los escenarios 23 a 25 y 28.
4. Fase 12: documentación y cierre; T180 queda como verificación manual pendiente, igual que T132.

Nota: el administrador inicial queda con el cambio de contraseña pendiente (FR-024) y, hasta US5, solo puede cerrar sesión; para validar US2–US4 antes de US5, las pruebas lo crean con el cambio ya resuelto mediante `DatosPrueba`.

---

## Notes

- `[P]` = archivos distintos y sin dependencias de tareas incompletas.
- La etiqueta `[Story]` da la trazabilidad entre tarea e historia.
- Cada historia debe poder completarse y probarse por separado.
- Comprobar que las pruebas fallan antes de implementar.
- No hacer commits salvo que se pidan.

---

## Phase 13: Convergence

- [X] T182 CRITICAL Eliminar de `tests/Api.Pruebas/Apoyo/DatosPrueba.cs` el método `ObtenerIdDelAdministradorAsync`, que no se usa en ninguna prueba, y volver a comprobar que no queda otro código sin uso en los archivos tocados por RF9 per Constitution V (contradicts)
- [X] T183 Sustituir en `tests/Aplicacion.Pruebas/Autenticacion/CambiarContrasenaPruebas.cs`, prueba `Con_cantidad_uno_solo_se_rechaza_la_actual`, la aserción `Assert.Empty(usuario.HistorialContrasenas.Where(...).Skip(1))` (siempre se cumple) por una que compruebe que con `Cantidad` = 1 el historial queda vacío per US7/AC5 (partial)
- [X] T184 Actualizar la sección «Verificación pendiente» de `README.md` para mencionar también el escenario 29 de RF9 (T180) y los escenarios 20 a 29 del quickstart, además de T132 per T175 y T180 (partial)
