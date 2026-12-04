# Reto M5 — Evaluando críticamente tecnologías emergentes de IA

Certificado en Desarrollo de Software Asistido por IA (Tecnológico de Monterrey) · Módulo 5 · Nicolás Sierra Gallástegui · diciembre de 2026

**Tecnología evaluada:** Spec-Driven Development (SDD) con GitHub Spec Kit (`specify-cli` 1.4.8.dev0, commit `9a5f602`), comparado contra la línea base actual: prompt directo a Claude Code con un `CLAUDE.md` de convenciones.

**Caso:** un módulo de seguridad nuevo (inicio de sesión, usuarios, roles y permisos por opción de menú), solo API, en .NET 10 con Clean Architecture. Fase 1: construirlo desde cero. Fase 2 (escenario no ideal): un cambio de requisito ambiguo a medio camino (caducidad e historial de contraseñas, sin números).

## Resultados en una tabla

| | Fase 1 base | Fase 1 SDD | Fase 2 base | Fase 2 SDD |
|---|---|---|---|---|
| Costo (`/cost`) | $2.96 | $11.88 (×4.0) | $1.05 | $7.32 (×7.0) |
| Intervenciones humanas | 0 | 3 | 0 | 2 |
| Pruebas (verificadas fuera del agente) | 170/170 | 355/355 | 185/185 | 425/425 |
| Lista de seguridad oculta (18 puntos) | **18/18** | 16/17 | 16/17 | **18/18** |

Hallazgo central: el código de SDD tiene una escalada de privilegios (`experimento/sdd/src/Aplicacion/Usuarios/AsignarRolesAUsuario.cs`) que su especificación nunca pidió prevenir, y que cuatro compuertas automáticas de SDD (checklist de la spec, `analyze` y dos pasadas de `converge`) dejaron pasar. **Recomendación: pilotear, no adoptar todavía.** El reporte completo está en `entrega/`.

## Contenido

| Carpeta | Contenido |
|---|---|
| `entrega/` | Reporte final en la plantilla Word del curso y su fuente en markdown |
| `docs/bitacora.md` | Decisiones, horas, resultados y lecciones, en orden cronológico |
| `investigacion/` | Investigación inicial: 12 fuentes, madurez, aplicabilidad, complejidad, 10 limitaciones e hipótesis H1–H6 |
| `experimento/insumos/` | Requisitos (RF1–RF8), convenciones y el cambio RF9, comunes a las dos corridas |
| `experimento/base/` | Línea base: código final (fases 1 y 2) y su `RESUMEN.md` |
| `experimento/sdd/` | SDD con Spec Kit: especificación, plan, tareas, contrato, código final y `RESUMEN.md` |
| `evaluacion/` | Métricas, las dos listas de evaluación (ocultas para los agentes durante el experimento) y notas por fase |
| `evidencia/` | Copia del código al cierre de la fase 1 (`fase1-snapshot/`) y capturas |

Las listas de `evaluacion/` no se compartieron con los agentes mientras corría el experimento; se publican aquí porque ya terminó.
