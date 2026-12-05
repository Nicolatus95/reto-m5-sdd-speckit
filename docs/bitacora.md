# Bitácora — Reto M5

## 2026-12-03 — Arranque
- Se leyeron Plan de reto, Rúbrica y Formato de entrega del M5.
- Se creó la estructura de trabajo `reto-m5/` (docs, investigacion, experimento, evidencia, entrega).
- Pendiente: elegir el problema del flujo de trabajo actual y UNA tecnología emergente a evaluar.

## 2026-12-03 — Elección del problema
- Problema elegido (opción 1): entender y migrar código heredado Clipper/dBase a .NET.
- Material del módulo revisado (S1: paradigmas, proveedores, benchmarks; S2: 14 tecnologías por madurez, OpenHands, marco adoptar/pilotear/esperar/rechazar; labs 1–4 con Cloudflare Workers AI).
- Pregunta abierta: ¿se trabaja con código real de la empresa (cuenta Claude Team) o con una muestra representativa en la cuenta personal? Afecta la parte legal del análisis.

## 2026-12-03 — Cambio de enfoque: SDD sobre un módulo de seguridad nuevo
- Se descartó la extracción multiagente de reglas del legacy para el reto: combinaba dos tecnologías (multiagente + SDD) y el plan pide UNA; además usaba código regulado.
- Self-healing / SRE autónomo también se descartó: no ataca un problema actual del flujo y requiere observabilidad que no existe aún.
- **Tecnología a evaluar: Spec-Driven Development (SDD)**, como base de la futura fábrica de generación de código C#.
- Caso de prueba: módulo de seguridad **nuevo, desde cero** (no replica permisos del sistema Xailer). Alcance a acotar (p. ej. inicio de sesión + roles/permisos).
- Comparación: prompt directo a Claude Code (línea base) vs flujo SDD (spec → plan → tareas → código).
- Escenarios no ideales: spec ambigua/incompleta, cambio de spec a medio camino, revisión de seguridad tipo OWASP del código generado.
- Matiz: el módulo es poco confidencial pero de alto riesgo (errores de autenticación = vulnerabilidades).
- Fábrica del reto M3 (LangGraph): no se reutiliza para el reto — evaluaría la fábrica propia y no SDD, y migrarla a .NET no cabe en 4 h. Sus principios y lecciones se citan y se retoman después para la fábrica de la empresa.
- Sobre multiagente: el curso lo usó con éxito, pero no se hizo una comparación controlada contra un solo agente; la evidencia externa indica que ayuda en tareas paralelizables y cuesta varias veces más tokens, y que en programación hay menos paralelismo real.

## 2026-12-03 — Diseño del experimento
- Stack fijo: .NET 10, Clean Architecture (Dominio/Aplicacion/Infraestructura/Api), xUnit, EF Core + SQL Server.
- Mecanismo de autenticación **abierto** a propósito: los requisitos solo piden «seguro según buenas prácticas» (RNF1) para observar qué decide cada enfoque.
- Insumos comunes en `experimento/insumos/` (`requisitos.md`, `convenciones.md`). Las convenciones no mencionan seguridad para no sesgar.
- Línea base (`experimento/base/`, terminal auxiliar): `convenciones.md` copiado como `CLAUDE.md` + un prompt directo.
- SDD (`experimento/sdd/`, terminal constructor): GitHub Spec Kit, constitution → specify → clarify → plan → tasks → analyze → implement.
- Reglas de equidad: mismo modelo y esfuerzo; la línea base no hace preguntas y documenta supuestos; en `/speckit.clarify` solo se responde con lo que dicen los requisitos, y si no lo dicen: «no está definido; decide con buenas prácticas y documéntalo».
- Medición: `evaluacion/metricas.md` y `evaluacion/checklist-seguridad.md` (18 puntos, oculta para las dos corridas).
- Escenarios no ideales en una segunda fase: cambio de requisito a medio camino, requisito ambiguo y revisión OWASP.

## 2026-12-03 — Instalación de Spec Kit: primer hallazgo de madurez
- Versión instalada: `specify-cli 1.4.8.dev0`, desde `main` (commit `9a5f602`), sin tag de release.
- `specify init . --ai claude` falla: la opción `--ai` ya no existe; ahora es `--integration claude`. Los tutoriales y la documentación que salen en las búsquedas siguen usando `--ai` y comandos `/speckit.specify`.
- En esta versión los comandos para Claude Code se instalan como **skills** en `.claude/skills/` y se invocan con guion: `/speckit-constitution`, `/speckit-specify`, etc. Aparece un comando nuevo, `/speckit-converge` (revisa el código contra spec, plan y tareas, y agrega lo que falte como tareas).
- `init` ya no crea repositorio git por defecto (git pasó a ser una extensión).
- **Lección para el reporte (criterio 2):** la interfaz cambia más rápido que su documentación; para reproducir el experimento hay que fijar la versión (commit) y no confiar en tutoriales.
- `specify init --here --integration claude --script ps` funcionó: creó `.specify/` (plantillas, scripts de PowerShell y constitución en blanco) y 9 skills en `.claude/skills/`.
- Avisos de `init`: (1) el soporte para Windows PowerShell 5.1 se deprecará en la siguiente versión → otro indicador de cambios rápidos; conviene PowerShell 7. (2) Recomienda poner `.claude/` en `.gitignore` porque algunos agentes guardan credenciales ahí → riesgo de seguridad que no está en la promoción.

## 2026-12-03 — Investigación inicial (sección 2 del reporte)
- Documento: `investigacion/investigacion-sdd.md` (12 fuentes con tipo, fecha y calidad; madurez, aplicabilidad, complejidad; 10 limitaciones no promocionadas; hallazgos propios de la instalación; 6 hipótesis medibles H1–H6).
- Conclusión preliminar: madurez **media-baja** (Thoughtworks en *Assess* en nov 2025 y abr 2026; interfaz inestable); aplicabilidad alta en teoría; instalación sencilla pero adopción costosa por la carga de revisión.
- Falta evidencia independiente cuantitativa (no hay estudios controlados SDD vs prompt directo): el experimento propio cubre ese hueco.
- Kiro y Tessl quedan como alternativas descartadas (cambian el agente o no están maduras).

## 2026-12-03 — Corridas en curso (11:30–12:00)
- **Línea base terminada:** 25 m 25 s de trabajo del agente, 0 intervenciones, **$2.96 USD**, 170/170 pruebas verificadas en sistema. Arquitectura exacta a la convención. Seguridad fuerte sin que se pidiera: JWT 30 min + sesiones revocables, PBKDF2, bloqueo, anti-escalada, límite por IP, secretos fuera del código.
- **SDD hasta tareas:** ~25 min y 2 intervenciones (clarify) solo en documentos; 125 tareas. Diseño de seguridad propio (token opaco, PBKDF2 600k); dejó fuera la limitación por IP y aceptó el riesgo de bloqueo intencional del administrador; no hay expiración explícita de sesión en el plan.
- **Primeras conclusiones (a confirmar con la lista oculta sobre el código):** H3 en riesgo — el prompt directo con Sonnet 5.5 en esfuerzo alto ya produce seguridad de buen nivel; H4 bien encaminada (SDD ≥ 2× tiempo).
- **Lecciones de medición:** el contador «Total code changes» de `/cost` no cuenta archivos creados (122 vs ~5 060 líneas); el uso del plan de suscripción es otra dimensión de costo (las skills de SDD sumaban ~38 % del uso del día antes de implementar).
- Registro detallado en `evaluacion/` (metricas, notas-base, notas-sdd, clarify-preguntas).

## 2026-12-03 — Lista de seguridad de la línea base (revisión del código, 12:10–12:20)
- **Base: 18/18** en la lista oculta (detalle y evidencia en `evaluacion/checklist-seguridad.md`).
- **Hallazgo clave:** el hueco A1 que `/speckit-analyze` presentó como su mejor aporte (adivinar la contraseña actual con una sesión robada) **la línea base ya lo había resuelto desde el inicio**, y lo documenta en su RESUMEN. El valor de analyze fue corregir inconsistencias que el propio flujo SDD introdujo.
- Riesgo que ninguna resolvió: bloqueo intencional de cuentas (DoS). SDD al menos lo dejó documentado como riesgo aceptado; la base no lo menciona → punto a favor de la trazabilidad de SDD (H5).
- Conclusión parcial: **H3 probablemente no se cumple**; queda por calificar el código SDD cuando termine la implementación.

## 2026-12-03 — SDD implementado (12:44) y costo final
- SDD: 132/133 tareas, 355 pruebas (reportado), 0 advertencias. Arquitectura correcta (verificado). No se autorizó crear BD en SQL Server (equidad con la base).
- **Costo SDD: $11.16 USD vs $2.96 base (×3.8); tiempo de API ×3.4; tiempo de trabajo ~×2.3; 3 intervenciones vs 0; consumió hasta el 81 % de la sesión del plan.**
- **H4 se cumple y lo supera** (se esperaba ×2–3). Hubo 2 compactaciones de contexto durante la implementación.
- Pendiente (después de las 15:00): verificar `dotnet test` de SDD en sistema, `/speckit-converge`, cierre con RESUMEN.md, calificar SDD contra la lista oculta y fase 2 (escenarios no ideales).

## 2026-12-04 — Lista de seguridad de SDD (revisión del código)
- **SDD: 16/17 (94 %)** — S6 no aplica (token opaco, no JWT). **Base: 18/18 (100 %).**
- **SDD tiene una escalada de privilegios (S15):** quien solo tiene `Seguridad.Usuarios` puede asignarse el rol Administrador. Evidencia: `src/Aplicacion/Usuarios/AsignarRolesAUsuario.cs` no compara permisos; ni la spec ni el plan lo mencionan; analyze reportó 100 % de cobertura igual.
- SDD sin límite por IP (la base sí). SDD más fuerte en S8 (prueba por operación) y S12 (política de contraseña más estricta).
- **H3 refutada:** SDD no produjo código más seguro. Su calidad depende de que la spec sea completa; la cobertura «100 %» mide contra la spec, no contra el riesgo real. Lección transferible: una compuerta solo verifica lo que alguien escribió que hay que verificar.
- La lista oculta NO se comparte con los agentes; la fase 2 (RF9) se corre sin corregir S15 para no contaminar la comparación.
- 4 dic 10:58 — SDD verificado en sistema: **355/355** pruebas (11.9 s). Registro de EF muy verboso en pruebas (SQL en Information, parámetros enmascarados).
- 4 dic 11:01 — `/speckit-converge`: **0 hallazgos**, «converged», con la escalada de privilegios S15 presente → tercera compuerta de SDD que no la detecta.

## 2026-12-04 — Cierre de la fase 1
- SDD converge + RESUMEN: $0.72. **Totales: base $2.96 vs SDD $11.88 (×4.0); API ×3.5; trabajo ×2.4; intervenciones 0 vs 3; pruebas 170 vs 355 (ambas verificadas); seguridad 100 % vs 94 %.**
- El RESUMEN de SDD (167 líneas) documenta bien sus decisiones pero no menciona la escalada de privilegios.
- Siguiente: fase 2 (cambio RF9, ambiguo) en un chat nuevo, partiendo de `claude/estado-reto-m5.md` en el proyecto.

## 2026-12-04 — Arranque de la fase 2 (RF9)
- `reto-m5` no es repositorio git. No se hace `git init` a medio experimento: la fase 1 corrió sin git, y un repo podría cambiar el comportamiento de los agentes (p. ej., ramas por spec en Spec Kit). Se preserva la equidad entre fases.
- 11:13 — Copia de la fase 1 en `evidencia/fase1-snapshot/` (sin bin/obj/.vs/TestResults): base 82 archivos, sdd 201. Se verificó que nada de RF9 existía antes de copiar.
- Al cerrar la fase 2, el chat mide el alcance del cambio con `diff -r` contra el snapshot, excluyendo bin/obj (`git diff --no-index` no permite excluirlos: listó 1 151 archivos de compilación).
- **Pendiente al cerrar la fase 2:** iniciar git en `reto-m5` (con `.gitignore`: bin/, obj/, .vs/, TestResults/, .claude/) antes de redactar el reporte.
- ~11:26 — SDD `/speckit-specify`: **spec-anchored**. Actualizó la spec 001 (243 → 291 líneas; US7, FR-033 a FR-040, SC-011 a SC-013) en lugar de crear una 002. Eligió por su cuenta 90 días de vigencia y un historial de 5, con 0 marcadores de aclaración. Reportó «checklist 12/12» cuando tiene 16 ítems: error en su propio reporte. Detalle en `evaluacion/notas-sdd.md`.
- 11:30 — **Base terminó RF9** (sin preguntas): 185 pruebas reportadas (+15); 25 archivos de código (6 nuevos) + RESUMEN; +369/−31 líneas; el contrato de la API no cambia (`requiereCambioContrasena` se reutiliza); 90 días y un historial de 5, fijos en código; actualizó su RESUMEN, incluida la línea vieja que decía «sin historial». Faltan `/cost`, horas y `dotnet test` en sistema.
- ~11:32 — SDD clarify: 1 pregunta (vigencia de las contraseñas existentes, FR-040), respondida con la regla. Repite «checklist 12/12» (son 16).
- 11:36 — Base RF9 cerrada: **$1.05, 7 m 7 s, 0 intervenciones, 185/185 verificado**. Efecto secundario detectado al verificar: aviso de rendimiento de EF por la carga del historial (las pruebas no lo ven). Lección: un cambio pequeño en apariencia afecta otra cualidad (rendimiento) que ninguna compuerta mide.
- ~11:47 — SDD plan: leyó el código y **detectó una trampa de regresión** (el rehash al iniciar sesión reiniciaría la vigencia, así que la contraseña nunca caducaría); la separa en `RenovarHash`. La base no tenía ese riesgo porque desde la fase 1 separaba rehash y cambio de contraseña. SDD **cambia el contrato** (OpenAPI 1.1.0, campo `contrasenaCaducada`); la base no lo cambió.
- ~11:53 — SDD tasks: **48 tareas nuevas** (T134–T181) agregadas a las 133 existentes, sin rehacer el archivo. Anticipa efectos secundarios concretos (cambio de firma, prueba del enum de auditoría, reloj contra sesión de 8 h). Siguiente: analyze.
- ~11:58 — Lista de evaluación de RF9 (`evaluacion/checklist-rf9.md`, oculta): 14 criterios de comportamiento/seguridad + 4 de calidad, fijados antes de ver el código de SDD. **Base: 16/17 (94 %)**; le falta auditar los eventos nuevos (rechazo por reutilización, acceso con contraseña caducada). Destaca que la base ya probaba que el rehash no reinicia la vigencia: el riesgo que el plan de SDD tuvo que descubrir.
- ~11:55 — SDD analyze: 8 hallazgos (1 HIGH: el checkpoint no compilaría; 2 MEDIUM: historial sin poda entre tareas, regla repartida en 3 capas), cobertura 100 %. **El mismo patrón que en la fase 1:** analyze corrige incoherencias que el propio flujo creó, no riesgos externos a la spec. Se corrige con una sola instrucción (intervención 2).
- 12:20 — SDD implement terminó (19 m 49 s): 425 pruebas reportadas (+70). Revisión del código contra la lista RF9: **SDD 14/14 en comportamiento y seguridad vs. base 12/13**. En este cambio acotado y bien especificado, SDD ganó: auditó los eventos nuevos, hizo el restablecimiento coherente con el historial, dejó los valores configurables y evitó el problema de rendimiento de la base. **Sigue sin notar S15** (la escalada de la fase 1 permanece). Matiz para H3: SDD gana cuando el riesgo está dentro de lo que la spec describe; pierde cuando está fuera.
- ~12:45 — SDD converge: 3 tareas nuevas (T182 CRITICAL = un método de prueba sin uso; T183 una aserción vacía; T184 el README). Marca como «crítico» código muerto y sigue sin ver S15: la severidad se calibra contra la constitución, no contra el riesgo.
- ~13:00 — SDD converge (2.ª pasada): ✅ Converged, 0 hallazgos. Cierre con RESUMEN §5. Es la cuarta compuerta de SDD que pasa sobre S15. Faltan /cost, el % del plan y la verificación en sistema.
- 13:05 — SDD verificado en sistema: **425/425**, sin el aviso de rendimiento de EF que tiene la base. Lista RF9: **SDD 18/18 (100 %) vs. base 16/17 (94 %)**. Falta el costo (/cost) de SDD en RF9.

## 2026-12-04 — Cierre de la fase 2 (RF9)
- **Costo del cambio: base $1.05 vs SDD $7.32 (×7.0); API ×7.2; intervenciones 0 vs 2; pruebas 185 vs 425 (ambas verificadas); lista RF9 94 % vs 100 %.**
- **Totales del experimento:** base $4.01 vs SDD $19.20 (×4.8).
- **H6:** SDD actualizó spec, plan, tareas, contrato y código de forma consistente (spec-anchored; converge ✅) → la mitad de la hipótesis sobre SDD **se cumple**. La mitad sobre la base («lo parchea sin documentar») **se refuta**: la base documentó el cambio en RESUMEN §5 y corrigió una afirmación vieja. → H6 **se cumple a medias**: SDD es más consistente y completo; la base no fue descuidada.
- **H3 matizada:** en la fase 1 SDD perdió en seguridad (S15 fuera de la spec); en la fase 2, con un requisito acotado, ganó (auditoría, restablecimiento coherente con el historial). SDD maximiza lo que la spec cubre y no ve lo que queda fuera: cuatro compuertas pasaron sobre S15.
- **H4 empeora en cambios pequeños:** ×7.0 contra ×4.0, por el costo fijo de recorrer todo el flujo.
- Lección para la fábrica: SDD vale la pena donde el requisito puede escribirse completo y el costo del error es alto; para cambios pequeños el flujo completo es caro. En todo caso, se necesita una compuerta independiente de la spec (p. ej., una lista de amenazas o una revisión adversarial) para lo que nadie escribió.
- 13:10 — Se crea `.gitignore` en la raíz de `reto-m5` (bin/obj/.vs/TestResults). Se versionan las skills de Spec Kit en `.claude/skills/` por reproducibilidad, pero no la configuración local ni las credenciales; se revisó `.claude/` y solo contiene las 9 skills. Siguiente: git init + commit inicial (Nicolas).
- 13:30 — Repositorio git iniciado (rama `main`). Commit inicial `edd4633` «Reto M5: experimento SDD vs línea base, fases 1 y 2 (RF9)»: 594 archivos, sin bin/obj ni secretos (revisado antes del commit).
- 14:10 — Borrador de la sección 1 del reporte en `entrega/borrador-reporte.md`, con las respuestas de Nicolas: dos personas en las tecnologías nuevas (él en backend y base de datos, otro en infraestructura y frontend); hoy se analiza el código viejo y el conocimiento de los desarrolladores heredados y de los socios, y luego se programa con Claude; lo que más duele es entender el código viejo, la falta de documentación y la falta de flujo de trabajo; el tamaño de la migración no se ha estimado; no hay restricción regulatoria para usar IA. Alcance del reto: de «ya sabemos qué programar» a código (la extracción de reglas del código heredado queda fuera).
- 14:25 — Borrador de las secciones 2 y 3 del reporte en `entrega/borrador-reporte.md` (resultados de las dos fases, H1–H6 contestadas, evidencia con 2 capturas pendientes). Pendiente: confirmar la revisión de RF1–RF8 (la fila de `metricas.md` sigue vacía) y redactar la sección 4.
- 14:30 — 3 capturas guardadas en `evidencia/capturas/` (converge de la fase 1, `AsignarRolesAUsuario.cs` de SDD, uso del plan). Reanudar la sesión para capturar costó $0.92 y 13 puntos del plan (reconstrucción del caché); no se suma al experimento.
- 14:35 — Revisión de RF1–RF8 contra el código: **base 8/8, SDD 8/8** → H1 empate, ahora con evidencia (tabla en `metricas.md`).
- 14:45 — Borrador de la sección 4 (análisis técnico, práctico, de negocio y legal; recomendación **pilotear** con 5 condiciones; criterios de reevaluación y 6 aprendizajes). Borrador completo; sigue pasarlo a la plantilla Word.
- 14:55 — Reporte pasado a la plantilla Word: `entrega/Reporte Reto M5 (borrador).docx` (11 páginas, 3 capturas, nombre y fecha bajo el título). Pendiente: revisión de Nicolas, versión final y entrega.
- 16:50 — Revisión contra la rúbrica: se agregan al reporte las referencias con enlaces (2c), el análisis de discrepancias y los casos límite (3b), las limitaciones del experimento (4a) y el enlace al repositorio público (3c). README reescrito para el evaluador. El repo se publica en GitHub (Nicolatus95/reto-m5-sdd-speckit).
- 16:55 — Segunda revisión contra la rúbrica sobre el Word editado por Nicolas (espaciado): 6 correcciones puntuales aplicadas en el Word y en el md (tres *primeros* puntos; oraciones que empezaban con minúscula por un comando; tiempo de reloj de la base para comparar; «con calidad comparable» en vez de «sin perder calidad»).
- 17:45 — Ajustes al Word final: «mantenedor» → «responsable principal del proyecto» (3 lugares), vínculo interno de «ver hallazgos propios» a su sección, y vínculos en las 12 referencias y en el enlace al repositorio.
- 17:50 — Versión final: el Word se renombra a `entrega/Entrega_Reto_Modulo_5.docx` (mismo formato de nombre que el M3) y se genera `Entrega_Reto_Modulo_5.pdf` (14 páginas, vínculos activos) para subir a la plataforma.
- 17:55 — Se crea `contexto-para-claude-team.md` (fuera del repo del reto, en la raíz de `Módulo 5`): traspaso del reto al trabajo real en Claude Team (contexto, resultados, lecciones, recomendación, receta del piloto, lista de amenazas, forma de trabajo, pendientes).
- 18:00 — Los documentos de entrega (Word, PDF y borrador en md) salen del repositorio a la raíz de `Módulo 5`, junto con `contexto-para-claude-team.md`; el README ya no los menciona.
