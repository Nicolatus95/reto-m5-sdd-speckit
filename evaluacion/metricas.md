# Métricas de las corridas

Mismo modelo y nivel de esfuerzo en las dos. Anotar hora de inicio y fin, y la salida de `/cost` al terminar.

| Métrica | Base | SDD | Cómo se mide |
|---|---|---|---|
| Modelo / esfuerzo | Sonnet 5.5 / alto | Sonnet 5.5 / alto | configuración de la sesión |
| Tiempo total (min) | 25.4 (25 m 25 s, terminó 11:52) | ~59 (≈25 de documentos + ≈34 de implementación; terminó ~12:44) → ×2.3 | inicio → `dotnet test` en verde |
| Tokens / costo | **$2.96 USD** estimado; Sonnet 140.2k salida, 6.9M lectura de caché, 217.7k escritura de caché (97 % desde caché); API 13 m 28 s, reloj 31 m 16 s | **$11.16 USD** (×3.8); Sonnet 465.4k salida, 30.8M lectura de caché, 860.9k escritura (97 % desde caché); API 45 m 59 s (×3.4), reloj 1 h 23 m 37 s; 2 compactaciones de contexto. **+ converge y cierre: $0.72, API 1 m 24 s → total SDD $11.88 (×4.0) y API 47 m 23 s (×3.5)** | `/cost` al cerrar la sesión |
| Intervenciones humanas | 0 | 3 hasta implementar (2 clarify + corrección de analyze) | respuestas, correcciones o reintentos que tuve que dar |
| Compila sin errores | Sí (verificado) | Sí (verificado) | `dotnet build` |
| Advertencias de compilación | 0 (`TreatWarningsAsErrors`) | 0 (reportado) | `dotnet build` |
| Pruebas (pasan / total) | **170 / 170 verificado** en sistema (12.6 s; compilación 16 s) | **355 / 355 verificado** en sistema (11.9 s; compilación 15.5 s) | `dotnet test` |
| Requisitos funcionales cumplidos | **8/8** (revisado el 4 dic, 14:35; extras no pedidos: reactivar usuario, catálogo de opciones del menú) | **8/8** (revisado el 4 dic, 14:35; extras no pedidos: restablecer contraseña por un administrador, catálogo de opciones del menú) | revisión manual RF1–RF8 contra controladores, casos de uso y datos iniciales |
| Lista de seguridad | /18 | /18 | `checklist-seguridad.md` |
| Respeta dependencias entre capas | Sí (verificado en los .csproj) | Sí (verificado en los .csproj) | referencias de los `.csproj` |
| Reglas en `Dominio/Reglas/` | Sí, 4 reglas | Sí, 6 reglas | revisión manual |
| Archivos / líneas de código | Producción: 47 .cs / 2 229 líneas · Pruebas: 16 .cs / 2 258 (sin migraciones) | Producción: 85 .cs / 3 237 · Pruebas: 59 .cs / 5 534 (sin migraciones) | conteo |
| Documentos generados | RESUMEN.md | spec, plan, research, data-model, contrato OpenAPI, quickstart, tasks (133 tareas), README: ~1 787 líneas de specs | spec, plan, tareas, RESUMEN |

## Escenarios no ideales (segunda fase)
| Escenario | Base | SDD |
|---|---|---|
| Cambio de requisito a medio camino (se aplica igual a las dos) | | |
| Requisito ambiguo o incompleto | | |
| Revisión de seguridad tipo OWASP del código generado | | |

## Notas sobre la medición
- «Total code changes: 122 líneas» de `/cost` **no sirve** como métrica: el código real son ~5 060 líneas; el contador parece incluir solo ediciones, no archivos creados. Usar el conteo de archivos.
- Tiempo de trabajo del agente («Baked») 25 m 25 s vs reloj de sesión 31 m 16 s (incluye espera antes y después). Para comparar se usa el tiempo de trabajo.
- Uso del plan a las 11:58: 41 % de la sesión actual (se reinicia a las 15:00), 9 % de la semana; sin créditos extra. En las últimas 24 h, las skills de SDD sumaban ~38 % del uso (tasks 14 %, plan 13 %, specify 5 %, constitution 3 %, analyze 2 %, clarify 1 %) **antes de implementar**.
- Verificación independiente de la línea base (11:59, terminal sistema): 170/170. Avisos en la salida: `HttpsRedirectionMiddleware: Failed to determine the https port` (esperado en el host de pruebas, indica que la redirección HTTPS sí está configurada → S16); acentos mal mostrados en consola (código de página de PowerShell, cosmético). El registro de alta del administrador no muestra la contraseña (indicio para S14).
- SDD hasta implementar (12:51): 81 % de la sesión del plan consumido (base: dejó la sesión en 41 %). `/speckit-implement` = 55 % del uso del día. `/speckit-converge` y el cierre se posponen al reinicio de las 15:00 para no cortarse a medias.
- Contador `/cost` de SDD: 4 183 líneas agregadas (sigue sin contar todos los archivos creados: el total real es ~8 800 líneas de C# + ~1 800 de specs).
- Verificación independiente de SDD (4 dic, 10:58, terminal sistema): 355/355. Salida de ~7 150 líneas porque EF Core registra cada comando SQL en nivel Information (la base lo baja a Warning); los parámetros salen enmascarados (`?`), así que no expone datos (S14 se mantiene). Las «Excepción no controlada en GET /pruebas/error» son de una prueba intencional del manejador de errores 500.

## Cierre de la fase 1 (4 dic, 11:07)
| | Base | SDD |
|---|---|---|
| Costo total | $2.96 | **$11.88 (×4.0)** |
| Tiempo de API | 13 m 28 s | 47 m 23 s (×3.5) |
| Tiempo de trabajo | 25 m 25 s | ~60 min (×2.4) |
| Intervenciones | 0 | 3 |
| Pruebas verificadas | 170/170 | 355/355 |
| Lista de seguridad | 18/18 (100 %) | 16/17 (94 %), escalada de privilegios |
| Compuertas propias que pasaron sobre S15 | — | checklist 16/16, analyze 100 %, converge 0 hallazgos |

## Fase 2 — Cambio RF9 (4 dic)
| Métrica | Base | SDD |
|---|---|---|
| Costo (`/cost`) | **$1.05**; Sonnet 31.9k salida, 2.4M lectura de caché, 121.9k escritura (95 % desde caché, 21 solicitudes); Haiku $0.0001 | **$7.32 (×7.0)**; Sonnet 225.7k salida, 27.8M lectura de caché, 567.8k escritura (98 % desde caché, 122 solicitudes); 1 reconstrucción de caché (compactación) |
| Tiempo de API | 3 m 22 s | **24 m 8 s (×7.2)**; reloj de la sesión 1 h 38 m 43 s |
| Tiempo de trabajo | **7 m 7 s** («Baked», terminó 11:30 → inicio ≈11:23) | ~98 min de reloj (≈11:22–13:00, con esperas entre fases); implement 19 m 49 s; sin el tiempo de trabajo exacto de cada fase |
| Intervenciones | 0 | 2 (1 respuesta a clarify + 1 corrección de analyze) |
| Pruebas | **185 / 185 verificado** en sistema (11:36; 12.2 s; compilación 16.3 s); 0 advertencias de compilación | **425 / 425 verificado** en sistema (13:05; 13.3 s; compilación 20.3 s) |
| Alcance (diff contra el snapshot, sin bin/obj ni fines de línea; archivos nuevos contados completos) | 25 archivos de código (6 nuevos, 19 modificados) + RESUMEN; src +441/−19, pruebas +285/−11 | 48 archivos de código (9 nuevos); src +706/−20, pruebas +1 178/−14; specs +529/−40; README +11, RESUMEN +28 |
| ¿Cambia el contrato de la API? | No | Sí, aditivo y versionado (OpenAPI 1.1.0) |
| Valores elegidos | 90 días; historial de 5; fijos en código | 90 días; historial de 5; «configurables» según la spec |
| Documentación del cambio | Sección 5 «Cambio RF9» en RESUMEN.md + corrigió una línea vieja | Spec 001 actualizada (spec-anchored), plan, research, data-model, contrato, quickstart, tasks (+48), README y RESUMEN |
| Lista RF9 (oculta) | **16/17 (94 %)** (falta auditar los eventos nuevos) | **14/14 en comportamiento**; 2 de calidad por verificar |

- `/cost` «Total code changes: 0 lines» otra vez no sirve (hubo +369 líneas): confirma que el contador no es una métrica confiable.
- Uso del plan a las 11:34: 29 % de la sesión (se reinicia a las 15:40) y 19 % de la semana. En 24 h, `/speckit-implement` (de la fase 1) es el 52 % del uso. El propio panel sugiere «correr /speckit-implement en un modelo más barato» → posible ajuste para la fábrica, pero rompería la equidad del experimento; no se aplica.
- Verificación de la base en sistema (11:36): 185/185. **Aviso nuevo** de EF Core en ejecución (no de compilación): `MultipleCollectionIncludeWarning`. Ahora el repositorio de usuarios carga dos colecciones (roles + historial de contraseñas) en una sola consulta, sin `QuerySplittingBehavior`, lo que puede generar productos cartesianos y consultas lentas. Es de rendimiento, no de seguridad: un efecto secundario de «cargar siempre el historial», que ninguna prueba detecta porque usan SQLite con pocos datos.
- Uso del plan a las 12:00, antes de `/speckit-implement` de RF9: **43 %** de la sesión (era 29 % a las 11:34 → specify + clarify + plan + tasks + analyze + corrección de SDD consumieron ~14 puntos en ~25 min). Se reinicia a las 15:40.
- Uso del plan a las 13:02, al cerrar SDD RF9: **61 %** de la sesión (43 % a las 12:00 → implement + converge ×2 + implement de convergencia + cierre ≈ 18 puntos) y 24 % de la semana (19 % a las 11:34). En 24 h: implement 42 %, converge 11 %, plan 11 %, tasks 7 %, specify 5 %, analyze 3 %, clarify 1 %. **Converge subió del 3 % al 11 %** porque en esta fase corrió dos veces y la primera generó trabajo.
- Verificación de SDD en sistema (13:05): 425/425. Salida de ~6 700 líneas (EF sigue registrando el SQL en nivel Information). **Sin `MultipleCollectionIncludeWarning`** (la base sí lo tiene). El único `fail:` es la prueba intencional del manejador de errores (`GET /pruebas/error`), igual que en la fase 1.

## Cierre de la fase 2 (4 dic, 13:07)
| | Base | SDD |
|---|---|---|
| Costo del cambio RF9 | $1.05 | **$7.32 (×7.0)** |
| Tiempo de API | 3 m 22 s | 24 m 8 s (×7.2) |
| Tiempo de trabajo / reloj | 7 m 7 s | ~98 min de reloj (implement 19 m 49 s) |
| Intervenciones | 0 | 2 (clarify + corrección de analyze) |
| Pruebas verificadas | 185/185 (+15) | 425/425 (+70) |
| Líneas de código cambiadas (src + pruebas, diff contra el snapshot) | +726 / −30 | +1 884 / −34 (+ specs +529/−40, docs +39) |
| Lista RF9 (oculta) | 16/17 (94 %): falta auditoría | **18/18 (100 %)** |
| Compuertas propias | — | analyze 8 hallazgos (corregidos), converge 3 tareas → ✅ Converged |
| ¿Corrigió o notó S15? | n/a | No (cuarta compuerta que pasa sobre ella) |

## Totales del experimento (fase 1 + fase 2)
| | Base | SDD |
|---|---|---|
| Costo | $2.96 + $1.05 = **$4.01** | $11.88 + $7.32 = **$19.20 (×4.8)** |
| Tiempo de API | 16 m 50 s | 1 h 11 m 31 s (×4.2) |
| Intervenciones | 0 | 5 |
| Seguridad (fase 1, 18 puntos) | 100 % | 94 % (escalada de privilegios) |
| Cambio RF9 (18 puntos) | 94 % | 100 % |

- `/cost` «Total code changes» de SDD: +261/−20, cuando el diff real son ~+1 900 líneas de código. Tercera vez que el contador no sirve.
- Proporción del costo: en el cambio pequeño la sobrecarga de SDD fue mayor (×7.0) que al construir el módulo (×4.0): el flujo completo (specify → … → converge ×2) tiene un costo fijo que no baja con el tamaño del cambio.
- **14:30 — Reanudar la sesión de SDD solo para tomar capturas costó $0.92** ($7.32 → $8.24; escritura de caché 567.8k → 797.4k) y subió la sesión del plan de 61 % a 74 %: al reanudar se reconstruye el caché del contexto completo. **No se suma al costo del experimento** (fase 2 SDD = $7.32). Lección: reanudar una sesión larga no es gratis; para evidencia, conviene capturar en el momento.
- La captura de converge que se tomó es la de la **fase 1** (10:59, 355 pruebas), no la de la fase 2; sirve igual como evidencia de la compuerta que pasa sobre S15.

## Revisión de RF1–RF8 (4 dic, 14:35)
| RF | Base | SDD |
|---|---|---|
| RF1 Inicio de sesión | ✅ `POST api/autenticacion/inicio-sesion` (anónimo) → JWT + sesión | ✅ `POST api/autenticacion/iniciar-sesion` (anónimo) → token opaco |
| RF2 Cierre de sesión | ✅ `cierre-sesion` revoca la sesión | ✅ `cerrar-sesion` cierra la sesión |
| RF3 Usuarios (alta, consulta, edición, desactivación) | ✅ GET, GET id, POST, PUT, `desactivar` (+ `activar`) | ✅ GET, GET id, POST, PUT (con `Activo`, que desactiva) |
| RF4 Roles (alta, consulta, edición; opciones por rol) | ✅ GET, GET id, POST, PUT (+ catálogo de opciones) | ✅ GET, GET id, POST, PUT (+ `api/opciones-menu`) |
| RF5 Varios roles; permisos = unión | ✅ `PUT usuarios/{id}/roles`; `OpcionesAsignadas` = `SelectMany` de los roles | ✅ `PUT usuarios/{id}/roles`; `CalculoPermisos` = `SelectMany().Distinct()` |
| RF6 Menú del usuario | ✅ `GET api/menu` | ✅ `GET api/menu` |
| RF7 Autorización por opción del menú | ✅ `[AutorizarOpcion]` por controlador + `FallbackPolicy` autenticada | ✅ políticas `OpcionSeguridad*` por controlador; sesión obligatoria en los demás |
| RF8 Cambio de contraseña | ✅ `cambio-contrasena` (pide la actual) | ✅ `cambiar-contrasena` (pide la actual) |
| Datos iniciales (admin + 5 opciones) | ✅ | ✅ |
→ **H1: empate (8/8 y 8/8).** Las opciones `Catalogos`, `Operaciones` y `Reportes` existen en el catálogo, pero no tienen operaciones en este módulo (fuera de alcance en ambas).
