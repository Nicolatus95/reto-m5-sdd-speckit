---

description: "Task list for the security module (001-modulo-seguridad)"
---

# Tasks: Módulo de seguridad

**Input**: Design documents from `/specs/001-modulo-seguridad/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/api-seguridad.openapi.yaml, quickstart.md

**Tests**: se incluyen tareas de pruebas porque la constitución (IV) exige pruebas xUnit sin servidor de base de datos y la spec pide verificación por operación (SC-001). Dentro de cada historia, las pruebas se escriben antes de la implementación y deben fallar primero.

**Organization**: las tareas se agrupan por historia de usuario, en el orden de prioridad de la spec (P1, P1, P2, P2, P2, P3). La Fase 2 concentra lo que necesitan todas las historias.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede ejecutar en paralelo (archivos distintos, sin dependencia de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1…US6); no se usa en Setup, Foundational ni Polish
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

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Fase 1)**: sin dependencias; puede empezar de inmediato.
- **Foundational (Fase 2)**: depende de Setup y **bloquea** todas las historias.
- **User Stories (Fases 3–8)**: dependen de la Fase 2. Se implementan en orden de prioridad: US1, US2, US3, US4, US6, US5.
- **Polish (Fase 9)**: depende de las historias que se vayan a entregar.

### User Story Dependencies

- **US1 (P1)**: tras la Fase 2; no depende de otras historias.
- **US2 (P1)**: tras la Fase 2; no depende de US1 ni de US3/US4, porque `DatosPrueba` crea usuarios, roles y sesiones directamente sin usar el endpoint de inicio de sesión. Comparte `ExtensionesApi.cs` y `ResultadoAutorizacion.cs` con la Fase 2.
- **US3 (P2)**: tras la Fase 2; usa `ProtectorAdministracion` (ya en la Fase 2) y las políticas por opción de US2 (`T087`), por lo que conviene terminar US2 antes.
- **US4 (P2)**: igual que US3; además usa `Rol` y `IRepositorioRoles` de la Fase 2. Puede ir en paralelo con US3 si se coordinan las ediciones de las interfaces de repositorio (`T105` y `T093`).
- **US6 (P2)**: modifica `IniciarSesion.cs` de US1 (`T075`), así que depende de US1.
- **US5 (P3)**: depende de US1 (sus pruebas verifican el nuevo acceso con el inicio de sesión) y de US6 (comprueba que los fallos de contraseña actual bloquean el inicio de sesión). Su endpoint está en `ContrasenaController`, un archivo propio.

### Within Each User Story

- Las pruebas se escriben primero y deben fallar.
- Entidades y reglas (Fase 2) → casos de uso (`Aplicacion`) → DTO → controlador.
- Las tareas que modifican un archivo creado antes (`T119`, `T088`, `T093`) no son [P].

### Parallel Opportunities

- Fase 1: las tareas `[P]` de `.props`, `.csproj` pueden ir juntas; `T012` va al final.
- Fase 2: las reglas y entidades del dominio (excepto `T019` y `T020`, que se referencian entre sí) en paralelo con las interfaces de `Aplicacion`; las pruebas de cada capa en paralelo entre sí.
- Tras la Fase 2, US1 y US2 pueden avanzar en paralelo; US3 y US4 después de US2; US6 después de US1; US5 después de US6.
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

Nota: el administrador inicial queda con el cambio de contraseña pendiente (FR-024) y, hasta US5, solo puede cerrar sesión; para validar US2–US4 antes de US5, las pruebas lo crean con el cambio ya resuelto mediante `DatosPrueba`.

---

## Notes

- `[P]` = archivos distintos y sin dependencias de tareas incompletas.
- La etiqueta `[Story]` da la trazabilidad entre tarea e historia.
- Cada historia debe poder completarse y probarse por separado.
- Comprobar que las pruebas fallan antes de implementar.
- No hacer commits salvo que se pidan.
