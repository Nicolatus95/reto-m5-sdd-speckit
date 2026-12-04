<!--
Sync Impact Report
- Version change: (plantilla sin completar) → 1.0.0
- Principios modificados: ninguno renombrado; los 5 marcadores de la plantilla se definen por primera vez.
  - I. Dependencias entre capas (Clean Architecture)
  - II. Reglas de negocio en el Dominio
  - III. Casos de uso contra abstracciones
  - IV. Pruebas sin infraestructura externa
  - V. Estilo y nomenclatura
- Secciones añadidas: Stack Tecnológico; Puertas de Calidad
- Secciones eliminadas: ninguna
- Origen del contenido: ../insumos/convenciones.md (Stack, Arquitectura, Estilo). Los puntos de
  Governance son mecánica de proceso requerida por la plantilla, no principios de ingeniería.
- Pendientes (TODO):
  - TODO(PROJECT_NAME): el insumo no nombra el proyecto; se usa un nombre descriptivo provisional.
-->
# Proyecto API .NET Constitution

## Core Principles

### I. Dependencias entre capas (Clean Architecture)
La solución MUST organizarse en los proyectos `Dominio`, `Aplicacion`, `Infraestructura` y `Api`,
más un proyecto de pruebas por cada capa que lo necesite. Las referencias entre proyectos MUST
limitarse a las siguientes:

- `Dominio` no depende de ningún otro proyecto.
- `Aplicacion` → `Dominio`.
- `Infraestructura` → `Aplicacion`, `Dominio`.
- `Api` → `Aplicacion`, `Infraestructura`.

Cualquier referencia fuera de este grafo MUST NOT introducirse.

Justificación: el sentido único de las dependencias mantiene el núcleo del negocio aislado de los
detalles de framework y persistencia.

### II. Reglas de negocio en el Dominio
Las reglas de negocio MUST implementarse en `Dominio/Reglas/`. Los demás proyectos MUST NOT
duplicar ni reimplementar esas reglas; solo las invocan.

Justificación: una sola ubicación para las reglas evita divergencias y facilita probarlas de forma
aislada.

### III. Casos de uso contra abstracciones
Los casos de uso MUST vivir en `Aplicacion` y MUST depender únicamente de interfaces. Las
implementaciones de esas interfaces MUST vivir en `Infraestructura`.

Justificación: invertir la dependencia permite sustituir la persistencia y otros servicios sin
modificar los casos de uso, y hace posible probarlos con dobles.

### IV. Pruebas sin infraestructura externa
Las pruebas MUST escribirse con xUnit y MUST NOT requerir un servidor de base de datos para
ejecutarse. Cada capa que contenga lógica propia MUST tener su proyecto de pruebas.

Justificación: pruebas que corren en cualquier entorno, sin dependencias externas, son rápidas y
reproducibles.

### V. Estilo y nomenclatura
Los nombres del dominio (entidades, casos de uso, reglas) MUST estar en español; las palabras
técnicas propias del framework MUST permanecer en inglés. El código MUST NOT contener código
muerto ni comentarios que describan lo obvio.

Justificación: un lenguaje del dominio consistente y un código sin ruido facilitan su lectura y
mantenimiento.

## Stack Tecnológico

- Plataforma: .NET 10 con C# y ASP.NET Core Web API.
- Persistencia: SQL Server mediante Entity Framework Core.
- Pruebas: xUnit.

Cambiar cualquiera de estos elementos MUST tratarse como una enmienda a esta constitución.

## Puertas de Calidad

- `dotnet build` MUST completarse sin errores desde la raíz de la solución.
- `dotnet test` MUST pasar desde la raíz de la solución, sin servidor de base de datos disponible.
- Toda revisión de cambios MUST verificar el cumplimiento de los principios I a V.

## Governance

Esta constitución prevalece sobre cualquier otra práctica del proyecto.

- **Enmiendas**: toda modificación MUST documentarse, indicar su justificación y quedar reflejada
  en el informe de impacto antes de aplicarse.
- **Versionado** (semántico): MAJOR para eliminar o redefinir principios de forma incompatible;
  MINOR para añadir un principio o sección, o ampliar materialmente su guía; PATCH para
  aclaraciones y correcciones de redacción.
- **Cumplimiento**: las especificaciones, planes y tareas MUST verificarse contra estos principios,
  y cualquier desviación MUST justificarse explícitamente.

**Version**: 1.0.0 | **Ratified**: 2026-12-03 | **Last Amended**: 2026-12-03
