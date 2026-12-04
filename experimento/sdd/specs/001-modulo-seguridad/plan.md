# Implementation Plan: Módulo de seguridad

**Branch**: `001-modulo-seguridad` | **Date**: 2026-12-03 | **Updated**: 2026-12-04 (cambio RF9) | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-modulo-seguridad/spec.md`. El cambio RF9 (US7, FR-033 a FR-040,
SC-011 a SC-013) se aplica sobre el código ya implementado; ver la sección
[Cambio RF9: aplicación sobre el código existente](#cambio-rf9-aplicación-sobre-el-código-existente).

## Summary

API REST de seguridad para un sistema financiero interno: inicio y cierre de sesión, administración de usuarios y
roles, asignación de roles con permisos como unión, menú por usuario, autorización de cada operación por opción de
menú y cambio de contraseña, con las protecciones propias de un sistema financiero (bloqueo por intentos fallidos,
política de contraseñas, auditoría, errores sin detalles internos).

Enfoque técnico (decisiones en [research.md](research.md)):

- Clean Architecture con `Dominio`, `Aplicacion`, `Infraestructura` y `Api`. Las reglas de negocio puras están en
  `Dominio/Reglas/`; los casos de uso en `Aplicacion` dependen de interfaces.
- Sesión mediante un token opaco guardado en servidor (solo su hash SHA-256), de modo que el cierre de sesión, la
  desactivación y el cambio de contraseña lo invalidan de inmediato, y los permisos se calculan en cada petición.
- Contraseñas con PBKDF2-HMAC-SHA256 (600 000 iteraciones) del propio .NET, sin dependencias de terceros.
- Autorización con una política por opción del catálogo y una prueba por reflexión que impide acciones sin proteger.
- Persistencia con EF Core 10 sobre SQL Server; las pruebas usan dobles en memoria y SQLite en memoria, nunca un
  servidor de base de datos.
- **RF9 (vigencia e historial de contraseñas)**: la caducidad se calcula, no se almacena: cada usuario guarda la
  fecha de su último cambio de contraseña y `PoliticaVigenciaContrasena` decide si caducó. Una contraseña caducada
  reutiliza la restricción de "cambio pendiente" que ya existe (solo cambiar contraseña o cerrar sesión). El
  historial guarda las contraseñas anteriores solo como hashes PBKDF2 y `PoliticaHistorialContrasena` decide cuáles
  cuentan como recientes (R16 a R22).

## Technical Context

**Language/Version**: C# con .NET 10 (SDK `10.0.401` verificado en el entorno)

**Primary Dependencies**: ASP.NET Core Web API (controladores), `Microsoft.EntityFrameworkCore.SqlServer` y
`Microsoft.EntityFrameworkCore.Design` (EF Core 10), `Microsoft.AspNetCore.OpenApi`. Sin librerías de terceros para
hash, validación, mediación ni *mocking*. Las versiones se fijan con gestión central de paquetes
(`Directory.Packages.props`).

**Storage**: SQL Server mediante Entity Framework Core, con migraciones en `Infraestructura`

**Testing**: xUnit. `Dominio.Pruebas` y `Aplicacion.Pruebas` sin infraestructura; `Infraestructura.Pruebas` y
`Api.Pruebas` con SQLite en memoria (`Microsoft.EntityFrameworkCore.Sqlite`, dependencia exclusiva de los proyectos de
prueba; el almacenamiento de producción sigue siendo SQL Server),
`Microsoft.AspNetCore.Mvc.Testing` y `Microsoft.Extensions.TimeProvider.Testing`. `dotnet build` y `dotnet test`
deben pasar desde la raíz de la solución sin servidor de base de datos.

**Target Platform**: servidor Linux o Windows con ASP.NET Core; consumido por un front web (Angular) de otro origen

**Project Type**: servicio web (API REST), sin front en este alcance

**Performance Goals**: inicio de sesión y obtención del menú en menos de 2 s en uso normal (SC-003); el costo del
hash es de décimas de segundo

**Constraints**: invalidación inmediata de sesiones; permisos vigentes en cada petición (SC-005); respuestas de fallo
de inicio de sesión indistinguibles en contenido y tiempo (SC-007); sin contraseñas, hashes ni tokens en respuestas
ni registros; HTTPS y orígenes CORS configurados

**Scale/Scope**: sistema interno de cientos de usuarios y decenas de sesiones simultáneas; 11 rutas (RF9 no añade
ninguna) y 6 entidades (usuario, rol, opción de menú, sesión, evento de seguridad y contraseña histórica) con sus
tablas de relación. El historial guarda como máximo 4 filas por usuario con los valores por defecto de RF9

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Constitución v1.0.0 (`.specify/memory/constitution.md`).

| Principio o regla | Cumplimiento en el plan | Antes de Fase 0 | Después de Fase 1 |
|---|---|---|---|
| I. Dependencias entre capas | Cuatro proyectos con el grafo `Aplicacion → Dominio`, `Infraestructura → Aplicacion, Dominio`, `Api → Aplicacion, Infraestructura`; `Dominio` sin referencias. Las pruebas de arquitectura de `Api.Pruebas` verifican las referencias de los `.csproj` | Pasa | Pasa |
| II. Reglas de negocio en el Dominio | Política de contraseñas, de bloqueo, de sesión, cálculo de permisos, formato del nombre de usuario y regla de administración (quién es administrador y autodesactivación) en `Dominio/Reglas/` (R7); `Aplicacion` e `Infraestructura` no las reimplementan | Pasa | Pasa |
| III. Casos de uso contra abstracciones | Casos de uso en `Aplicacion` con interfaces (repositorios, unidad de trabajo, hasheador, generador de tokens, `TimeProvider`); implementaciones en `Infraestructura` | Pasa | Pasa |
| IV. Pruebas sin infraestructura externa | xUnit; dobles en memoria y SQLite en proceso; un proyecto de pruebas por cada capa con lógica propia (las cuatro) | Pasa | Pasa |
| V. Estilo y nomenclatura | Entidades, casos de uso, reglas, rutas y campos del dominio en español; términos del framework en inglés (`Controller`, `Middleware`, `DbContext`) | Pasa | Pasa |
| Stack tecnológico | .NET 10, C#, ASP.NET Core Web API, SQL Server con EF Core, xUnit. SQLite solo como dependencia de pruebas (R8): no altera el stack de producción ni requiere servidor | Pasa | Pasa |
| Puertas de calidad | `dotnet build` y `dotnet test` desde la raíz, sin base de datos (ver [quickstart.md](quickstart.md)) | Pasa | Pasa |

Sin violaciones; no se requiere justificación de complejidad.

**Re-evaluación con RF9 (2026-12-04)**, antes de la Fase 0 y después de la Fase 1 de este cambio:

| Principio o regla | Cumplimiento del cambio RF9 | Antes | Después |
|---|---|---|---|
| I. Dependencias entre capas | No se añaden proyectos ni referencias; la entidad y las reglas nuevas viven en `Dominio`, el cambio en el repositorio es una operación nueva de una interfaz de `Aplicacion` | Pasa | Pasa |
| II. Reglas de negocio en el Dominio | La vigencia (`PoliticaVigenciaContrasena`) y la selección y poda de recientes (`PoliticaHistorialContrasena`) van en `Dominio/Reglas/`; `Aplicacion` solo las invoca. La comparación contra un hash usa un predicado recibido, así `Dominio` no conoce al hasheador | Pasa | Pasa |
| III. Casos de uso contra abstracciones | Los casos de uso siguen usando `IHasheadorContrasena` y `IRepositorioUsuarios`; la implementación de la consulta con historial va en `Infraestructura` | Pasa | Pasa |
| IV. Pruebas sin infraestructura externa | Tiempo controlado con `FakeTimeProvider`; el historial se prueba con dobles en memoria y SQLite en memoria | Pasa | Pasa |
| V. Estilo y nomenclatura | Nombres en español (`ContrasenaHistorica`, `ContrasenaCambiadaUtc`, `PoliticaVigenciaContrasena`); sin código muerto: la comprobación suelta de "igual a la actual" se absorbe en la regla del historial | Pasa | Pasa |
| Stack y puertas de calidad | Sin paquetes nuevos; una migración nueva; `dotnet build` y `dotnet test` siguen sin servidor | Pasa | Pasa |

## Project Structure

### Documentation (this feature)

```text
specs/001-modulo-seguridad/
├── plan.md              # Este archivo (/speckit-plan)
├── research.md          # Fase 0 (/speckit-plan)
├── data-model.md        # Fase 1 (/speckit-plan)
├── quickstart.md        # Fase 1 (/speckit-plan)
├── contracts/
│   └── api-seguridad.openapi.yaml   # Fase 1 (/speckit-plan)
├── checklists/
│   └── requirements.md
└── tasks.md             # Fase 2 (/speckit-tasks; NO lo crea /speckit-plan)
```

### Source Code (repository root)

```text
Seguridad.slnx
Directory.Build.props            # Nullable, ImplicitUsings, TreatWarningsAsErrors, net10.0
Directory.Packages.props         # versiones centralizadas

src/
├── Dominio/                     # sin dependencias
│   ├── Entidades/               # Usuario, Rol, OpcionMenu, Sesion, EventoSeguridad,
│   │                            #   ContrasenaHistorica (RF9)
│   ├── Reglas/                  # PoliticaContrasena, PoliticaBloqueo, PoliticaSesion,
│   │                            #   CalculoPermisos, ReglaNombreUsuario, ReglaAdministracion,
│   │                            #   PoliticaVigenciaContrasena y PoliticaHistorialContrasena (RF9)
│   └── Constantes/              # códigos del catálogo de opciones de menú
├── Aplicacion/                  # → Dominio
│   ├── Abstracciones/           # repositorios, IUnidadDeTrabajo, IHasheadorContrasena,
│   │                            #   IGeneradorTokens
│   ├── Autenticacion/           # IniciarSesion, CerrarSesion, CambiarContrasena, ValidarSesion
│   ├── Menu/                    # ObtenerMenuDeUsuario, ListarOpcionesMenu
│   ├── Usuarios/                # AltaUsuario, ConsultarUsuario, ListarUsuarios, EditarUsuario,
│   │                            #   AsignarRolesAUsuario, RestablecerContrasena
│   ├── Roles/                   # AltaRol, ConsultarRol, ListarRoles, EditarRol
│   ├── Auditoria/               # RegistrarEventoSeguridad
│   └── Comun/                   # Resultado, Error, opciones de configuración
├── Infraestructura/             # → Aplicacion, Dominio
│   ├── Persistencia/            # SeguridadDbContext, configuraciones, migraciones,
│   │                            #   repositorios, unidad de trabajo, InicializadorDatos
│   └── Seguridad/               # HasheadorPbkdf2, GeneradorTokens
└── Api/                         # → Aplicacion, Infraestructura
    ├── Controllers/             # Autenticacion, Menu, Usuarios, Roles, OpcionesMenu
    ├── Autenticacion/           # handler de token opaco, políticas por opción de menú
    ├── Middleware/              # manejo de errores (ProblemDetails), resultado de autorización
    ├── Contratos/               # DTO de solicitud y respuesta
    ├── appsettings.json
    └── Program.cs

tests/
├── Dominio.Pruebas/             # reglas y entidades
├── Aplicacion.Pruebas/          # casos de uso con dobles en memoria (carpeta Dobles/)
├── Infraestructura.Pruebas/     # mapeos, restricciones únicas, repositorios, hasheador,
│                                #   inicializador (SQLite en memoria)
└── Api.Pruebas/                 # integración HTTP (WebApplicationFactory), contrato de errores,
                                 #   CORS, cobertura de autorización por reflexión, grafo de referencias
```

**Structure Decision**: estructura de Clean Architecture con los cuatro proyectos de la constitución bajo `src/` y un
proyecto de pruebas por capa bajo `tests/`. Los cuatro proyectos de pruebas se justifican porque cada capa contiene
lógica propia (constitución IV). Una única solución en la raíz permite que `dotnet build` y `dotnet test` funcionen
sin argumentos. Los proyectos se llaman exactamente `Dominio`, `Aplicacion`, `Infraestructura` y `Api`.

## Trazabilidad de requisitos

| Requisito | Casos de uso (`Aplicacion`) | Ruta (`Api`) | Opción de menú |
|---|---|---|---|
| RF1 Inicio de sesión | `IniciarSesion` | `POST /api/autenticacion/iniciar-sesion` | pública |
| RF2 Cierre de sesión | `CerrarSesion` | `POST /api/autenticacion/cerrar-sesion` | solo sesión |
| RF3 Usuarios | `AltaUsuario`, `ConsultarUsuario`, `ListarUsuarios`, `EditarUsuario`, `RestablecerContrasena` | `/api/usuarios`, `/api/usuarios/{id}`, `/api/usuarios/{id}/restablecer-contrasena` | `Seguridad.Usuarios` |
| RF4 Roles | `AltaRol`, `ConsultarRol`, `ListarRoles`, `EditarRol`, `ListarOpcionesMenu` | `/api/roles`, `/api/roles/{id}`, `/api/opciones-menu` | `Seguridad.Roles` |
| RF5 Asignación de roles | `AsignarRolesAUsuario` | `PUT /api/usuarios/{id}/roles` | `Seguridad.Usuarios` |
| RF6 Menú del usuario | `ObtenerMenuDeUsuario` | `GET /api/menu` | solo sesión (contraseña vigente: ni pendiente ni caducada) |
| RF7 Autorización | `ValidarSesion` + políticas por opción | transversal | — |
| RF8 Cambio de contraseña | `CambiarContrasena` | `POST /api/autenticacion/cambiar-contrasena` | solo sesión |
| RF9 Vigencia e historial de contraseñas | `IniciarSesion`, `ValidarSesion`, `CambiarContrasena`, `RestablecerContrasena` (sin casos de uso nuevos) | las mismas rutas; sin rutas nuevas | las mismas que cada ruta |
| RNF1 Seguridad | reglas de `Dominio/Reglas/`, `RegistrarEventoSeguridad` | transversal | — |
| RNF2 Stack y arquitectura | — | — | — |

## Cambio RF9: aplicación sobre el código existente

Insumo: `../insumos/cambio-rf9.md`, ya especificado en la spec (US7, FR-033 a FR-040, SC-011 a SC-013) y con la
fecha de inicio para usuarios existentes aceptada como supuesto en la sesión de clarificación del 2026-12-04. El
código de las cuatro capas y sus pruebas ya existen y pasan; este cambio **modifica** archivos existentes y añade
pocos nuevos. Las decisiones están en [research.md](research.md) R16 a R22.

### Impacto por capa

| Capa | Cambio | Archivos |
|---|---|---|
| `Dominio` | Nueva entidad `ContrasenaHistorica`. `Usuario` gana `ContrasenaCambiadaUtc` y la lista de historial; `EstablecerContrasena` recibe la hora y la política de historial, registra la contraseña anterior y poda; `Crear` fija la fecha; se añade `RenovarHash` para el rehash de R3, que no cuenta como cambio. Dos reglas nuevas. `Usuario` gana `ContrasenaCaducada` y `TieneCambioPendiente`, única fuente del cálculo de «cambio pendiente» (constitución II, R17). `AccionSeguridad` gana `CaducidadContrasena` | nuevos: `Entidades/ContrasenaHistorica.cs`, `Reglas/PoliticaVigenciaContrasena.cs`, `Reglas/PoliticaHistorialContrasena.cs`; modificados: `Entidades/Usuario.cs`, `Entidades/AccionSeguridad.cs` |
| `Aplicacion` | `OpcionesSeguridad` gana `VigenciaContrasena` y `HistorialContrasena` con sus fábricas de política. `IRepositorioUsuarios` gana `ObtenerConHistorialContrasenasAsync`. `IniciarSesion` y `ValidarSesion` consultan esas dos operaciones del usuario y exponen la caducidad (`DebeCambiarContrasena` pasa a significar «restricción activa por cualquier causa» en `SesionIniciada` y `SesionAutenticada`); `IniciarSesion` usa `RenovarHash` y registra `CaducidadContrasena`. `CambiarContrasena` y `RestablecerContrasena` cargan al usuario con su historial y lo aplican. `AltaUsuario` y el sembrado no cambian: `Crear` ya recibe la hora y de ella toma la fecha de la contraseña inicial | modificados: `Comun/Error.cs` (nuevo error `contrasena_caducada`), `Comun/OpcionesSeguridad.cs`, `Abstracciones/IRepositorioUsuarios.cs`, `Autenticacion/IniciarSesion.cs`, `Autenticacion/ValidarSesion.cs`, `Autenticacion/CambiarContrasena.cs`, `Usuarios/RestablecerContrasena.cs` |
| `Infraestructura` | Mapeo de `ContrasenaHistorica` y de `ContrasenaCambiadaUtc`; implementación de la consulta con historial; migración nueva que rellena la fecha de los usuarios existentes con la hora de la migración (FR-040) | nuevos: `Persistencia/Configuraciones/ContrasenaHistoricaConfiguracion.cs`, migración `RF9_VigenciaHistorialContrasenas` (y su `Designer`); modificados: `Persistencia/SeguridadDbContext.cs`, `Persistencia/Configuraciones/UsuarioConfiguracion.cs`, `Persistencia/RepositorioUsuarios.cs`, `Persistencia/Migraciones/SeguridadDbContextModelSnapshot.cs` |
| `Api` | Reclamo `contrasena_caducada`; la política de contraseña vigente distingue la causa; nuevo código de error `contrasena_caducada`; la respuesta de inicio de sesión añade `contrasenaCaducada`; registro de las dos políticas nuevas y valores en `appsettings.json` | modificados: `Autenticacion/ReclamosSesion.cs`, `Autenticacion/AutenticacionTokenOpaco.cs`, `Autenticacion/PoliticasBase.cs`, `Middleware/ResultadoAutorizacion.cs`, `Contratos/Autenticacion/ContratosAutenticacion.cs`, `Controllers/AutenticacionController.cs`, `ExtensionesApi.cs`, `appsettings.json` |

### Compatibilidad y puntos delicados

- **Sin rutas nuevas ni cambios incompatibles**: `debeCambiarContrasena` pasa a ser `true` también por caducidad,
  así que un front que ya trate ese indicador sigue funcionando; `contrasenaCaducada` es un campo añadido. El
  contrato y la prueba que lo compara con las rutas no cambian de rutas ni de opciones de menú.
- **Rehash no es cambio**: hoy `IniciarSesion` llama a `EstablecerContrasena` para actualizar las iteraciones del hash.
  Con RF9 eso reiniciaría la vigencia y llenaría el historial, por lo que se separa en `RenovarHash` (R18).
- **Un solo significado de «cambio pendiente»**: `debeCambiarContrasena` (respuesta de inicio de sesión, sesión y
  reclamo) es verdadero por cualquier causa y `contrasenaCaducada` indica la causa; los calcula `Usuario` y `Api` solo
  lee los reclamos (R17). `UsuarioDto` conserva `debeCambiarContrasena` como el indicador persistente.
- **Comprobación de "igual a la actual"** (US5.3): se absorbe en la regla del historial, que incluye la contraseña
  actual. Cambia el texto del mensaje, así que las pruebas que lo comprueben se actualizan.
- **Orden de verificaciones en `CambiarContrasena`** (FR-038): bloqueo, contraseña actual, política, historial. El
  rechazo por reutilización no pasa por `RegistrarIntentoFallido`, pero sí se guarda su evento, porque hoy los
  rechazos por política no persisten nada.
- **Sin tareas en segundo plano**: la caducidad se evalúa en cada petición, igual que la sesión (R2) y los permisos.
- **Datos existentes** (FR-040): se resuelve en la migración, no en el arranque (R21). Antes de desplegar en un entorno
  con datos, la migración debe aplicarse como parte del despliegue.

### Estrategia de pruebas

Cada nivel sigue la constitución IV: `Dominio.Pruebas` para las dos reglas y el comportamiento de `Usuario`;
`Aplicacion.Pruebas` para los cuatro casos de uso con `FakeTimeProvider` y los dobles en memoria (que ganan el
método nuevo del repositorio); `Infraestructura.Pruebas` para el mapeo, la poda y la carga con historial sobre
SQLite; `Api.Pruebas` de extremo a extremo avanzando el reloj (US7 escenarios 1 a 8, SC-011 a SC-013). La migración
sobre datos existentes solo se puede verificar contra SQL Server; queda como escenario manual del quickstart.

### Orden recomendado de trabajo (insumo para `/speckit-tasks`)

1. Fase 10 de `tasks.md`: reglas, entidad, configuración, persistencia, migración y adaptación de lo existente, con el
   historial ya escrito y podado en los dos casos de uso, sin efecto visible.
2. US7, incremento A (vigencia): casos de uso, reclamos, error y contrato, con pruebas de extremo a extremo.
3. US7, incremento B (historial): rechazo por reutilización en `CambiarContrasena` y `RestablecerContrasena`.
4. Cierre: documentación, revisión contra la constitución, medición y verificación manual.

## Complexity Tracking

Sin violaciones de la constitución que justificar. La inclusión de SQLite como proveedor de pruebas se documenta en
[research.md](research.md) R8 y no constituye un cambio del stack.
