# Implementation Plan: Módulo de seguridad

**Branch**: `001-modulo-seguridad` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-modulo-seguridad/spec.md`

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

**Scale/Scope**: sistema interno de cientos de usuarios y decenas de sesiones simultáneas; 11 rutas y 5 entidades
(usuario, rol, opción de menú, sesión y evento de seguridad) con sus tablas de relación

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
│   ├── Entidades/               # Usuario, Rol, OpcionMenu, Sesion, EventoSeguridad
│   ├── Reglas/                  # PoliticaContrasena, PoliticaBloqueo, PoliticaSesion,
│   │                            #   CalculoPermisos, ReglaNombreUsuario, ReglaAdministracion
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
| RF6 Menú del usuario | `ObtenerMenuDeUsuario` | `GET /api/menu` | solo sesión (contraseña vigente) |
| RF7 Autorización | `ValidarSesion` + políticas por opción | transversal | — |
| RF8 Cambio de contraseña | `CambiarContrasena` | `POST /api/autenticacion/cambiar-contrasena` | solo sesión |
| RNF1 Seguridad | reglas de `Dominio/Reglas/`, `RegistrarEventoSeguridad` | transversal | — |
| RNF2 Stack y arquitectura | — | — | — |

## Complexity Tracking

Sin violaciones de la constitución que justificar. La inclusión de SQLite como proveedor de pruebas se documenta en
[research.md](research.md) R8 y no constituye un cambio del stack.
