# Convenciones del proyecto

Insumo común: en la línea base se copia como `CLAUDE.md`; en SDD alimenta `/speckit.constitution`.
Solo contiene convenciones de arquitectura y estilo (nada de seguridad, para no sesgar el experimento).

## Stack
- .NET 10, C#, ASP.NET Core Web API.
- Base de datos: SQL Server con Entity Framework Core. Las pruebas no deben requerir un servidor de base de datos.
- Pruebas: xUnit. `dotnet build` y `dotnet test` deben pasar desde la raíz de la solución.

## Arquitectura (Clean Architecture)
- Proyectos: `Dominio`, `Aplicacion`, `Infraestructura`, `Api` y un proyecto de pruebas por capa que lo necesite.
- Dependencias permitidas: `Aplicacion → Dominio`; `Infraestructura → Aplicacion, Dominio`;
  `Api → Aplicacion, Infraestructura`. `Dominio` no depende de nada.
- Las reglas de negocio van en `Dominio/Reglas/`.
- Los casos de uso van en `Aplicacion` y dependen de interfaces; las implementaciones van en `Infraestructura`.

## Estilo
- Nombres del dominio en español (entidades, casos de uso, reglas); palabras técnicas del framework en inglés.
- Sin código muerto ni comentarios obvios.
