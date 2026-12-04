# Borrador del reporte · Reto M5

Texto para pasar a la plantilla Word (`Formato_de_entrega_Modulo_5(2).docx`). Una sección a la vez; Nicolas revisa y corrige.

---

## 1. Identificación del Problema y Selección de Tecnología

### a) Problema o limitación identificada en tu flujo de trabajo actual

Trabajo en la migración de un sistema heredado de administración de fondos, regulado por la CONSAR, escrito en Clipper/Xailer con tablas DBase, hacia .NET con Clean Architecture en el backend y Angular en el frontend. Somos dos personas las que trabajamos con las tecnologías nuevas: yo me encargo del backend y la base de datos, y un compañero de la infraestructura y el frontend. El resto del equipo conoce el sistema heredado.

Hoy cada módulo se migra así: primero se analiza el código viejo y se reúne el conocimiento de los desarrolladores del sistema heredado y de los socios de la empresa; una vez que sabemos qué hay que programar, usamos Claude para escribir el código en C#.

El problema está en lo que pasa entre esos dos pasos:

- **El conocimiento no queda escrito.** Las reglas de negocio están en el código viejo y en la cabeza de pocas personas. No hay documentación del sistema heredado, y lo que descubrimos al analizarlo tampoco se documenta de forma sistemática: se usa para escribir el prompt y se pierde.
- **No hay un flujo de trabajo definido para generar el código.** Cada módulo se pide a la IA de forma distinta según quién y cuándo. No hay un formato común para describir qué debe hacer el módulo, ni un paso fijo de revisión antes de aceptar el código. Con dos personas en las tecnologías nuevas, cada decisión que no queda escrita es un riesgo de continuidad.
- **No hay trazabilidad entre requisito y código.** Cuando un requisito cambia (algo frecuente por la regulación), no hay una especificación que actualizar: el cambio se hace directo en el código, y la razón queda solo en la memoria de quien lo hizo.
- **No sabemos cuánto falta.** El tamaño total de la migración no se ha estimado, en parte porque no hay un inventario documentado de lo que hace el sistema viejo.

La limitación concreta que ataco en este reto es la segunda mitad del proceso: **cómo pasar de «ya sabemos qué hay que programar» a código C# de calidad, con un flujo repetible que deje documentación y trazabilidad**. Es la base de una «fábrica de software» con agentes de IA que quiero montar para la migración. La primera mitad (extraer las reglas del código heredado) queda fuera de alcance: es otro problema y requeriría otra tecnología.

### b) Tecnología emergente de IA seleccionada

**Spec-Driven Development (SDD) con GitHub Spec Kit** (`specify-cli` 1.4.8.dev0, commit `9a5f602`), usado con Claude Code (Sonnet 5.5).

SDD propone escribir primero una especificación (qué debe hacer el sistema y por qué), y a partir de ella generar, con un agente de IA y en pasos revisables, el plan técnico, la lista de tareas y el código. Spec Kit es el conjunto de herramientas de GitHub para seguir ese flujo: `constitution` (reglas del proyecto) → `specify` → `clarify` → `plan` → `tasks` → `analyze` → `implement` → `converge`.

### c) Justificación de la selección y expectativas iniciales

**Por qué SDD y no otra tecnología:**
- Ataca directamente los tres primeros puntos del problema: obliga a **escribir** lo que se va a programar (la spec queda como documentación), impone un **flujo de trabajo** fijo con pasos de revisión, y conecta cada tarea y cada parte del código con un requisito (**trazabilidad**).
- GitHub lo propone expresamente para modernizar sistemas heredados: capturar la lógica de negocio en una spec y regenerar sobre una arquitectura nueva.
- Funciona con Claude Code, la herramienta que ya usamos, así que no obliga a cambiar de agente.
- Su «constitución» se parece a lo que ya hacemos con `CLAUDE.md` (arquitectura en capas y convenciones).
- Descarté otras opciones: un sistema multiagente para extraer reglas del código heredado combinaba dos tecnologías y usaba código regulado; las herramientas de «autorreparación» en producción (SRE autónomo) no atacan un problema actual del flujo; Kiro y Tessl obligan a cambiar de agente o están menos maduras.

**Caso de prueba:** un **módulo de seguridad nuevo** (inicio de sesión, roles y permisos por opción de menú), que de todos modos hay que construir en la migración. Se hizo desde cero y con código genérico, sin usar código ni datos de la empresa. Es un buen caso porque los errores de seguridad son caros y se pueden verificar con una lista objetiva.

**Expectativas iniciales (hipótesis medibles):**

| # | Expectativa | Cómo se mide |
|---|---|---|
| H1 | SDD cumple más requisitos funcionales que el prompt directo | revisión contra los requisitos |
| H2 | SDD respeta mejor la arquitectura (capas, reglas en el dominio) gracias a la constitución | referencias entre proyectos y estructura |
| H3 | SDD produce código más seguro, porque `clarify` obliga a decidir lo ambiguo | lista de verificación de seguridad de 18 puntos, oculta para los agentes |
| H4 | SDD cuesta más: de 2 a 3 veces el tiempo y los tokens del prompt directo | `/cost` y tiempos |
| H5 | SDD deja mejor trazabilidad (decisiones y supuestos escritos) | artefactos de SDD frente al resumen de la línea base |
| H6 | Ante un cambio de requisito, SDD actualiza especificación y código de forma consistente; el prompt directo lo parchea sin documentar | escenario no ideal: cambio de requisito ambiguo a medio camino |

---

## 2. Evaluación Inicial de la Tecnología

### a) Resumen de fuentes consultadas y calidad de la información

Consulté 12 fuentes (la lista con enlaces está al final de esta sección):

| Tipo | Fuentes | Calidad / sesgo |
|---|---|---|
| Fabricante (GitHub / Microsoft) | Anuncio en GitHub Blog (sep 2025), guía técnica en Microsoft Developer Blog (sep 2025), documentación oficial de Spec Kit | Primarias, pero **promocionales**: describen beneficios y casos ideales, no límites. La documentación está **parcialmente desactualizada** frente a la versión que se instala hoy |
| Análisis independiente | Birgitta Böckeler en martinfowler.com (oct 2025), Thoughtworks Technology Radar sobre la técnica (nov 2025) y sobre la herramienta (abr 2026) | **Alta**: prueban las herramientas con equipos reales y señalan problemas |
| Académica | Preprint en arXiv (ene 2026) | Media-alta: buen marco conceptual, poca evidencia empírica y sin revisión por pares |
| Prensa técnica y practicantes | InfoWorld, Visual Studio Magazine, Scrum.org (may 2026) | Media: panoramas comparativos, declaraciones del responsable del proyecto y opiniones |
| Fabricante del modelo | Anthropic, sobre sistemas de varios pasos y agentes (2025–2026) | Primaria; útil para estimar el costo en tokens |
| Material del curso | M5, sesión 2 (tecnologías por madurez; marco adoptar / pilotear / esperar / rechazar) | Marco de evaluación; presenta SDD de forma optimista |

**Valoración general:** hay mucha información, pero casi toda es de opinión o de los fabricantes. **No encontré estudios controlados** que comparen SDD contra pedirle el código directamente a la IA con métricas de calidad. La evidencia independiente más sólida (Fowler/Böckeler y Thoughtworks) coincide en que funciona, pero con un costo de revisión alto. Por eso el experimento propio era necesario en lugar de confiar en la promoción.

### b) Evaluación de madurez técnica, aplicabilidad y complejidad

**Madurez: media-baja (emergente, en cambio rápido).**
- A favor: proyecto abierto de GitHub desde septiembre de 2025, ya en versión 1.x, con más de 100 mil estrellas, más de 200 colaboradores y unas 30 integraciones con agentes; Microsoft ya tiene capacitación oficial.
- En contra: Thoughtworks mantiene tanto la técnica como la herramienta en el anillo **«Assess»** (explorar, no adoptar) en noviembre de 2025 y en abril de 2026. La definición misma de SDD sigue cambiando, y la interfaz cambió más rápido que su documentación (ver hallazgos propios). El responsable principal del proyecto compara al agente con «un becario muy capaz, pero becario».

**Aplicabilidad a mi problema: alta en teoría.**
- GitHub lo propone para proyectos nuevos, para agregar funciones a sistemas existentes y para **modernizar sistemas heredados**, que es mi caso.
- Funciona con Claude Code, la herramienta que ya usamos.
- Su «constitución» coincide con lo que ya escribimos en `CLAUDE.md` (capas, convenciones).
- Duda previa: según Böckeler, en tareas medianas el flujo completo resultó excesivo frente a programar con IA directamente; un módulo de seguridad de 8 requisitos está en ese rango.

**Complejidad: baja para instalar, media-alta para adoptar.**
- Instalar es sencillo (`uv tool install` + `specify init`) y no requiere servicios externos.
- Lo costoso es el proceso: de 7 a 9 comandos por función, varios documentos por revisar, y saber cuánto detalle técnico poner en la especificación.
- Para un equipo donde la mayoría conoce el sistema heredado y no las tecnologías nuevas, exige aprender a escribir y revisar especificaciones; Thoughtworks señala que el mayor valor lo obtienen ingenieros con prácticas sólidas de arquitectura.

**Alternativas consideradas:** Kiro (AWS) cambia el agente y el modelo, y la comparación ya no aislaría el proceso; Tessl apuesta por mantener solo la especificación, pero es la menos madura; el modo plan de Claude Code es lo que uso hoy, y el responsable principal de Spec Kit dice que basta para trabajos puntuales y que Spec Kit vale cuando importa la trazabilidad, que es justo lo que quería probar.

### c) Limitaciones o riesgos identificados no mencionados en la promoción oficial

| # | Limitación o riesgo | Fuente |
|---|---|---|
| L1 | Es **spec-first**, no **spec-anchored**: crea una rama por especificación, lo que sugiere que la spec vive un cambio y no toda la vida de la función, pese a que GitHub promete especificaciones «vivas» | Böckeler |
| L2 | **Carga de revisión**: genera muchos documentos repetitivos y largos; revisar specs puede costar más que revisar código | Böckeler, Thoughtworks |
| L3 | **El agente no siempre obedece**: ignoró notas, duplicó clases o aplicó la constitución más allá de lo pedido. Las plantillas dan una **falsa sensación de control** | Böckeler |
| L4 | **Instrucciones que crecen sin control** hasta degradar el contexto (*context rot*) | Thoughtworks |
| L5 | **Código defensivo innecesario** y salida verbosa | Thoughtworks |
| L6 | **No determinista**: la misma spec no garantiza el mismo código | Böckeler |
| L7 | **«Cascada con markdown»**: si se busca la spec perfecta antes de programar, regresan los problemas del modelo en cascada | Scrum.org |
| L8 | **Costo**: más pasos significan más tokens; los flujos con muchos pasos consumen varias veces más que una interacción directa | Anthropic |
| L9 | **No garantiza calidad**: una spec incompleta genera código incompleto con apariencia de rigor; en seguridad, lo que la spec no dice puede quedar fuera | inferencia propia, probada en el experimento |
| L10 | **Datos y propiedad intelectual**: el flujo manda requisitos, arquitectura y código al proveedor del modelo; conviene una cuenta empresarial con términos de datos aprobados | contexto propio |

**Hallazgos propios al instalarlo (3 dic 2026):**
- La opción `--ai` que siguen usando tutoriales y documentación ya no existe; ahora es `--integration`.
- Los comandos cambiaron de `/speckit.specify` a `/speckit-specify`, y apareció uno nuevo (`/speckit-converge`) que la documentación consultada no menciona.
- El instalador avisa que el soporte de PowerShell 5.1 se retirará en la siguiente versión.
- El instalador advierte que la carpeta `.claude/` puede contener credenciales y recomienda excluirla de git.
- Conclusión: para reproducir resultados hay que **fijar la versión exacta** (en este reto, el commit `9a5f602`); la documentación no sigue el ritmo de los cambios.

**Referencias**
- GitHub Blog — *Spec-driven development with AI: Get started with a new open source toolkit* (sep 2025): https://github.blog/ai-and-ml/generative-ai/spec-driven-development-with-ai-get-started-with-a-new-open-source-toolkit/
- Microsoft Developer Blog — *Diving Into Spec-Driven Development With GitHub Spec Kit* (sep 2025): https://developer.microsoft.com/blog/spec-driven-development-spec-kit/
- Documentación oficial de Spec Kit (consultada dic 2026): https://github.github.com/spec-kit/
- B. Böckeler — *Understanding Spec-Driven-Development: Kiro, spec-kit, and Tessl*, martinfowler.com (oct 2025): https://martinfowler.com/articles/exploring-gen-ai/sdd-3-tools.html
- Thoughtworks Technology Radar — *Spec-driven development* (nov 2025): https://www.thoughtworks.com/radar/techniques/spec-driven-development
- Thoughtworks Technology Radar — *GitHub Spec Kit* (abr 2026): https://www.thoughtworks.com/radar/languages-and-frameworks/github-spec-kit
- D. Piskala — *Spec-Driven Development: From Code to Contract in the Age of AI Coding Assistants*, arXiv 2602.00180 (ene 2026): https://arxiv.org/abs/2602.00180
- M. Heller — *4 cutting-edge tools for spec-driven development*, InfoWorld (may 2026): https://www.infoworld.com/article/4171332/four-cutting-edge-tools-for-spec-driven-development.html
- *GitHub Spec Kit takes off as antidote to piecemeal vibe coding*, Visual Studio Magazine (may 2026): https://visualstudiomagazine.com/articles/2026/05/12/github-spec-kit-takes-off-as-antidote-to-piecemeal-vibe-coding.aspx
- *Spec-driven Development Isn't Waterfall – Unless You're Using It That Way*, Scrum.org (may 2026): https://www.scrum.org/resources/blog/spec-driven-development-isnt-waterfall-unless-youre-using-it-way
- Anthropic — *How we built our multi-agent research system* (jun 2025): https://www.anthropic.com/engineering/multi-agent-research-system
- Anthropic — *Building multi-agent systems: when and how to use them* (ene 2026): https://claude.com/resources/articles/building-multi-agent-systems-when-and-how-to-use-them
- Material del curso: M5, sesión 2 (tecnologías emergentes por madurez; marco adoptar / pilotear / esperar / rechazar).

---

## 3. Experimentación Práctica

### a) Descripción del experimento o prueba realizada

Comparé dos formas de generar el mismo módulo con el mismo agente:

- **Línea base:** prompt directo a Claude Code con un `CLAUDE.md` de convenciones (lo que hacemos hoy).
- **SDD:** GitHub Spec Kit con el flujo completo: `constitution` → `specify` → `clarify` → `plan` → `tasks` → `analyze` → `implement` → `converge`.

**Caso:** un módulo de seguridad nuevo, solo API: inicio de sesión, usuarios, roles y permisos por opción de menú (8 requisitos funcionales). Stack fijo: .NET 10, Clean Architecture (Dominio / Aplicación / Infraestructura / Api), EF Core con SQL Server y pruebas con xUnit.

**Reglas para que la comparación fuera justa:**
- El mismo modelo y nivel de esfuerzo en las dos corridas (Claude Sonnet 5.5, esfuerzo alto), cada una en una sesión nueva y en paralelo.
- Los mismos insumos escritos (`requisitos.md`, `convenciones.md`). El requisito de seguridad se dejó **abierto a propósito** («seguro según buenas prácticas»), y las convenciones no mencionan seguridad, para observar qué decide cada enfoque.
- La línea base no puede preguntar y debe documentar sus supuestos. En `clarify` de SDD solo respondí con lo que dicen los insumos; si no lo dicen: «No está definido; acepto tu recomendación y documéntala como supuesto».
- Los hallazgos de `analyze` se corrigieron con una sola instrucción, sin pistas mías.
- **Evaluación ciega:** una lista de verificación de seguridad de 18 puntos, escrita antes de ver el código y **nunca compartida con los agentes**. Las pruebas se verificaron por separado en una terminal propia, no con lo que reportaba el agente.

**Fase 1 — caso principal:** construir el módulo completo desde cero.

**Fase 2 — escenario no ideal:** con el módulo terminado, llega un cambio de requisito **ambiguo a propósito** (RF9: «las contraseñas deben caducar periódicamente y no se deben poder reutilizar las recientes», sin números). Prueba a la vez el cambio a medio camino y el requisito incompleto. Para evaluarlo hice una segunda lista oculta de 18 puntos, fijada antes de revisar el código de SDD.

### b) Resultados observados vs expectativas iniciales

**Fase 1 — construcción del módulo**

| | Línea base | SDD |
|---|---|---|
| Costo (`/cost`) | $2.96 USD | $11.88 USD (×4.0) |
| Tiempo de API | 13 min 28 s | 47 min 23 s (×3.5) |
| Tiempo de trabajo del agente | 25 min | ~60 min (×2.4) |
| Intervenciones humanas | 0 | 3 (2 respuestas a `clarify` + 1 corrección de `analyze`) |
| Pruebas (verificadas por mí) | 170/170 | 355/355 |
| Código de producción / pruebas | 47 archivos, 2 229 líneas / 2 258 líneas | 85 archivos, 3 237 líneas / 5 534 líneas + ~1 800 líneas de especificaciones |
| Arquitectura en capas | Correcta | Correcta |
| Lista de seguridad (18 puntos) | **18/18 (100 %)** | **16/17 (94 %)**, uno no aplica |

**Hallazgo central:** el código de SDD tiene una **escalada de privilegios**: quien solo tiene permiso para administrar usuarios puede asignarse a sí mismo el rol de Administrador. La especificación nunca lo pidió, y **tres compuertas de SDD pasaron sobre el error**: la checklist de calidad de la spec (16/16), `analyze` (100 % de cobertura de requisitos) y `converge` («converged», 0 hallazgos). Ni su resumen final lo menciona. La línea base, sin especificación, lo previó por su cuenta. SDD tampoco limitó los intentos por dirección IP; la línea base sí.

A favor de SDD: una prueba de protección para cada una de las 15 operaciones y una prueba contra el contrato OpenAPI, una política de contraseñas más estricta, el doble de pruebas y riesgos aceptados documentados por escrito (por ejemplo, que un atacante pueda bloquear a propósito la cuenta de un administrador, riesgo que la línea base ni menciona). El paso `analyze` encontró 14 problemas (1 crítico), pero todos eran incoherencias que el propio flujo había creado entre sus documentos; su mejor hallazgo de seguridad, la línea base ya lo había resuelto desde el inicio.

**Fase 2 — cambio de requisito ambiguo (RF9)**

| | Línea base | SDD |
|---|---|---|
| Costo del cambio | $1.05 USD | $7.32 USD (×7.0) |
| Tiempo de API | 3 min 22 s | 24 min 8 s (×7.2) |
| Tiempo | 7 min de trabajo (11 min de reloj) | ~98 min de reloj entre fases (implementación: 20 min) |
| Intervenciones humanas | 0 | 2 (1 pregunta de `clarify` + 1 corrección de `analyze`) |
| Pruebas (verificadas por mí) | 185/185 (+15) | 425/425 (+70) |
| Código cambiado (producción + pruebas) | +726 / −30 líneas | +1 884 / −34 líneas, más +529 / −40 en especificaciones |
| Lista RF9 (18 puntos) | 16/17 (94 %): no registra los eventos nuevos en la auditoría | **18/18 (100 %)** |
| Contrato de la API | Sin cambios | Cambio aditivo y versionado (OpenAPI 1.1.0) |
| Valores elegidos | 90 días, últimas 5 contraseñas, fijos en código | 90 días, últimas 5 contraseñas, configurables |

- Ante la ambigüedad, **los dos enfoques llegaron a las mismas decisiones** (90 días, historial de 5, usuarios existentes con el plazo completo). La línea base lo hizo sin preguntar; SDD hizo una sola pregunta en `clarify`.
- SDD **actualizó su especificación existente** en lugar de crear otra (**spec-anchored**), justo lo contrario de la limitación L1 que reportaban las fuentes. Su plan leyó el código y detectó una trampa real (el recálculo del hash al iniciar sesión habría reiniciado la vigencia, y las contraseñas nunca caducarían); la línea base ya la tenía resuelta desde la fase 1.
- En este cambio acotado, SDD fue mejor: registró en la auditoría los eventos nuevos, validó también el restablecimiento por un administrador contra el historial, dejó los valores configurables y evitó un problema de rendimiento que sí tiene la línea base (carga el historial de contraseñas en cada consulta de usuario).
- **La escalada de privilegios de la fase 1 siguió ahí.** El paso `converge` marcó como «CRITICAL» un método de prueba sin uso y, en su segunda pasada, declaró «✅ Converged» sin verla. Es la cuarta compuerta de SDD que pasa sobre ella.

**Totales del experimento:** línea base $4.01 contra SDD $19.20 (×4.8); 0 contra 5 intervenciones humanas.

**Resultados frente a las expectativas iniciales:**

| # | Expectativa | Resultado |
|---|---|---|
| H1 | SDD cumple más requisitos funcionales | **Empate**: 8/8 en las dos (revisión de cada requisito contra controladores, casos de uso y datos iniciales) |
| H2 | SDD respeta mejor la arquitectura | **Empate**: las dos respetan las capas; la línea base, solo con `CLAUDE.md` |
| H3 | SDD produce código más seguro | **Refutada en la fase 1** (perdió por un riesgo que la spec no describía) y **cumplida en la fase 2** (ganó dentro de un requisito acotado). SDD aprovecha al máximo lo que la spec cubre y no ve lo que queda fuera |
| H4 | SDD cuesta de 2 a 3 veces más | **Se cumple y se supera**: ×4.0 al construir y ×7.0 en el cambio pequeño, porque recorrer todo el flujo tiene un costo fijo |
| H5 | SDD deja mejor trazabilidad | **Se cumple**: especificación, plan, investigación, contrato y tareas al día, con supuestos y riesgos aceptados por escrito |
| H6 | Ante un cambio, SDD es consistente y la línea base parchea sin documentar | **Se cumple a medias**: SDD actualizó todo de forma consistente, pero la línea base no parchó a ciegas: documentó el cambio y corrigió una afirmación vieja de su propio resumen |

**Análisis de las discrepancias (por qué los resultados se separaron de lo esperado):**
- **La línea base fue mucho más fuerte de lo previsto (H1, H2 y H3 en la fase 1).** Las expectativas suponían que, sin una especificación, el agente dejaría huecos. Pero el modelo actual ya trae buenas prácticas de seguridad, y con un `CLAUDE.md` claro decidió por su cuenta lo que la especificación de SDD no pidió (límite por IP, regla contra la escalada de privilegios). Lo que SDD aporta se suma a lo que el modelo ya sabe, no lo sustituye.
- **El paso clarify no obligó a decidir lo importante (H3).** Esperaba que las preguntas cubrieran los riesgos. En la práctica, `clarify` hizo 2 preguntas en la fase 1 y 1 en la fase 2, todas sobre ambigüedades de lo que ya estaba escrito (si la desactivación es reversible, qué mensaje mostrar a una cuenta bloqueada, desde cuándo cuenta la vigencia). Ninguna abrió un riesgo que el texto no mencionara, como quién puede asignar qué roles. El flujo pregunta por lo que está escrito a medias, no por lo que no está escrito.
- **SDD ganó la fase 2 pero perdió la fase 1 (H3).** RF9 era un requisito acotado: todo su riesgo cabía en la especificación, y ahí SDD fue más exhaustivo (auditoría, restablecimiento, configurabilidad). La escalada de privilegios estaba fuera de lo que decía la especificación de la fase 1, y ningún paso del flujo mira fuera.
- **El costo superó lo esperado, y más en el cambio pequeño (H4).** Esperaba de 2 a 3 veces. Fue ×4.0 al construir y ×7.0 en el cambio, porque el flujo tiene un costo fijo: cada paso relee la especificación, el plan y las tareas completas, y `analyze` y `converge` generan trabajo extra (14 correcciones en la fase 1, 8 más 3 tareas nuevas en la fase 2), sin importar el tamaño del cambio.
- **La línea base no parchó a ciegas (H6).** Esperaba un parche sin documentar, pero el prompt pedía registrar decisiones y supuestos, y lo hizo bien. La diferencia real con SDD está en el alcance de esa documentación (un resumen contra especificación, plan, contrato y tareas), no en que una documente y la otra no.
- **SDD funcionó spec-anchored, al contrario de lo que reportaban las fuentes (L1).** La versión probada actualizó su especificación existente en lugar de crear otra. Puede deberse a la versión (las fuentes son de 2025) o a cómo se le pidió el cambio («sobre el módulo existente»); con una sola corrida no se puede distinguir.

**Casos límite y escenarios no ideales cubiertos:**
- Requisito de seguridad abierto a propósito («seguro según buenas prácticas»), sin decir cómo.
- Cambio de requisito a medio camino, sin números, con el módulo ya terminado.
- En las pruebas y en la revisión: el límite exacto de la vigencia (el instante en que caduca), una sesión abierta cuando la contraseña caduca, el único administrador con la contraseña caducada, un usuario reactivado con la contraseña caducada, una contraseña temporal que además está caducada, reutilizar una contraseña reciente y una que ya salió del historial, intentos repetidos de reutilización (no deben bloquear la cuenta), el recálculo del hash al iniciar sesión (no debe reiniciar la vigencia) y la migración de usuarios que ya existían.

### c) Evidencia del funcionamiento (capturas, métricas, observaciones específicas)

- **Repositorio público del reto:** https://github.com/Nicolatus95/reto-m5-sdd-speckit — código final de las dos corridas, la copia del estado al terminar la fase 1 (`evidencia/fase1-snapshot/`), las listas de evaluación y todos los registros. Las rutas que siguen son relativas a ese repositorio.
- `evaluacion/metricas.md`: salidas de `/cost`, tiempos y uso del plan de cada corrida.
- `evaluacion/checklist-seguridad.md` y `evaluacion/checklist-rf9.md`: las dos listas ocultas, con evidencia por punto (archivo y prueba).
- `evaluacion/notas-base.md`, `notas-sdd.md` y `clarify-preguntas.md`: observaciones fase por fase.
- `docs/bitacora.md`: decisiones, horas y resultados en orden cronológico.
- Verificación independiente de las pruebas (terminal propia, fuera de los agentes): línea base 170/170 → 185/185; SDD 355/355 → 425/425.
- **Captura 1** (`evidencia/capturas/captura1-converge-fase1.png`): `/speckit-converge` de la fase 1 (4 dic, 10:59) declara «converged» con 0 hallazgos de cualquier severidad y 355 pruebas en verde, con la escalada de privilegios presente en el código.
- **Captura 2** (`evidencia/capturas/captura2-asignar-roles-sdd.png`): `AsignarRolesAUsuario.cs` de SDD. Valida que los roles existan y que no se pierda el último administrador (`protector.VerificarTrasCambioAsync`), pero **nunca compara los permisos de quien asigna con los del rol asignado**: quien administra usuarios puede asignarse el rol de Administrador.
- **Captura 3** (`evidencia/capturas/captura3-uso-plan.png`): uso del plan de suscripción y costo acumulado de la sesión de SDD; en 24 h, `/speckit-implement` fue el 42 % del uso, y el propio panel sugiere usar un modelo más barato para implementar.

**Observaciones de medición:**
- El contador «Total code changes» de `/cost` no sirve como métrica: no cuenta los archivos creados (reportó 0 líneas en un cambio de +726, y +261 en uno de ~+1 900).
- El agente reportó mal sus propias métricas: dijo dos veces «checklist 12/12» cuando la lista tiene 16 puntos. No hay que creerle sin verificar.
- El uso del plan de suscripción es otra dimensión de costo: en la fase 1, SDD llevó la sesión del plan al 81 % y tuvo 2 compactaciones de contexto; la línea base la dejó en 41 %.

---
## 4. Análisis Crítico y Recomendación

### a) Análisis balanceado de ventajas y desventajas identificadas

**Perspectiva técnica**

| Ventajas observadas | Desventajas observadas |
|---|---|
| Trazabilidad real: cada tarea y cada prueba apuntan a un requisito; supuestos y riesgos aceptados quedan por escrito | **La calidad queda acotada por la especificación**: lo que nadie escribió no existe para el flujo. Una escalada de privilegios sobrevivió a cuatro compuertas automáticas |
| Pruebas mucho más exhaustivas (el doble en la fase 1, 70 contra 15 en la fase 2), incluida una prueba contra el contrato OpenAPI | Las compuertas (`analyze`, `converge`) miden contra la spec y la constitución, no contra el riesgo: marcaron como «CRITICAL» un método de prueba sin uso y no vieron la escalada |
| Dentro de un requisito acotado, gana en detalle: auditoría de eventos nuevos, configurabilidad, restablecimiento coherente, rendimiento | El paso `analyze` dedica su esfuerzo a corregir incoherencias que el propio flujo crea entre sus documentos (14 en la fase 1 y 8 en la fase 2) |
| Funcionó **spec-anchored** en la práctica: actualizó la spec existente ante el cambio, contra lo que advertían las fuentes | El agente reporta mal sus propias métricas («12/12» en una lista de 16) |
| Su plan lee el código antes de cambiarlo y detectó una trampa de regresión real | Herramienta inestable: CLI y comandos cambiaron respecto a la documentación; hay que fijar la versión |

**Perspectiva práctica (del equipo)**
- La línea base fue un rival mucho más fuerte de lo esperado. El modelo actual, con un buen `CLAUDE.md`, generó por sí solo un módulo seguro (18/18), con la arquitectura correcta y sin una sola pregunta. **El valor marginal de SDD se mide contra esa base, no contra «programar sin IA».**
- SDD **no es autónomo**: requirió 5 intervenciones humanas y produjo unas 2 300 líneas de especificaciones que alguien tiene que leer. En un equipo de dos personas en las tecnologías nuevas, **la revisión es el cuello de botella**, no la generación de código.
- A cambio, SDD ataca un dolor real del flujo actual: **el conocimiento que hoy no queda escrito**. La especificación funciona como documentación viva del módulo, lo que reduce el riesgo de depender de dos personas.

**Perspectiva de negocio**
- Costo directo: SDD costó 4.8 veces más en el total del experimento ($19.20 contra $4.01) y **7 veces más en un cambio pequeño**, porque recorrer todo el flujo tiene un costo fijo. En dinero es poco frente a una hora de desarrollador, pero también consume más del límite del plan de suscripción (en la fase 1 llevó la sesión al 81 %) y más horas de revisión.
- El beneficio de negocio no está en generar código más rápido (la línea base fue de 3 a 7 veces más rápida), sino en **la documentación y la trazabilidad**, que hoy no existen y que la migración necesita para no depender de la memoria de pocas personas.
- Riesgo de una falsa sensación de seguridad: un «✅ Converged» parece un sello de calidad. Si el equipo lo trata como tal, los errores que la spec no anticipó llegan a producción con apariencia de rigor.

**Perspectiva legal y de cumplimiento**
- No hay una restricción regulatoria (CONSAR) ni interna que impida usar IA para generar código. Aun así, el flujo envía requisitos, arquitectura y código al proveedor del modelo: para trabajo real conviene usar la cuenta empresarial (Claude Team), con sus términos de datos, y no la personal. En este reto se usó código nuevo y genérico, sin datos ni código de la empresa.
- Spec Kit advierte que la carpeta `.claude/` puede contener credenciales: hay que excluirla del control de versiones, salvo las skills.
- La trazabilidad requisito → tarea → prueba → código puede ser útil ante una auditoría, porque permite mostrar por qué existe cada parte del sistema.

**Limitaciones del propio experimento (para leer los resultados con cautela)**
- **Una sola corrida por enfoque y por fase.** El modelo no es determinista: otra corrida de SDD podría haber previsto la escalada de privilegios, u otra de la línea base no haberlo hecho. Los resultados muestran que puede pasar, no con qué frecuencia pasa.
- **Un solo modelo y un solo agente** (Claude Sonnet 5.5 con esfuerzo alto, en Claude Code). Con otro modelo, la distancia entre los dos enfoques puede cambiar.
- **Un caso genérico y nuevo**, no código real de la empresa ni un módulo extraído del sistema heredado, que es donde SDD promete más.
- **Sin SQL Server real:** las pruebas usan SQLite y dobles en memoria; las migraciones de base de datos solo se revisaron, no se ejecutaron (T132 y T180 de SDD quedaron pendientes).
- **El mismo evaluador diseñó el experimento y calificó.** Para reducir el sesgo, las listas se escribieron antes de ver el código y nunca se compartieron con los agentes, y las pruebas se verificaron fuera de la herramienta; aun así, una revisión de un tercero lo haría más sólido.
- **Versión fija** (`specify-cli` 1.4.8.dev0, commit `9a5f602`): los resultados pueden no valer para versiones posteriores.

### b) Recomendación fundamentada sobre la adopción de esta tecnología

Con el marco del curso (adoptar / pilotear / esperar / rechazar), la recomendación es **pilotear, no adoptar todavía**, con un alcance acotado y condiciones claras:

1. **Usar SDD donde el requisito se puede escribir completo y el error cuesta caro**: módulos nuevos con reglas de negocio complejas o reguladas (cálculos, validaciones de la CONSAR), donde la especificación tiene valor propio como documentación. Ahí su exhaustividad dentro de la spec (fase 2) justifica el costo.
2. **No usar el flujo completo para cambios pequeños o bien entendidos**: para eso basta el prompt directo con `CLAUDE.md` (o el modo plan de Claude Code), que fue de 3 a 7 veces más rápido y barato, con calidad comparable (94 % contra 100 % en la lista del cambio RF9).
3. **Agregar siempre una compuerta de verificación independiente de la especificación.** Es la condición más importante: una lista de amenazas (por ejemplo, basada en OWASP) o una revisión adversarial hecha por otra sesión o por una persona, que busque lo que la spec **no** dice. En este experimento, esa compuerta (la lista oculta) fue la única que encontró la escalada de privilegios.
4. **Fijar la versión** de Spec Kit en el repositorio y revisar los cambios antes de actualizarla.
5. **Medir durante el piloto** (2 o 3 módulos reales en Claude Team): costo, horas de revisión, defectos encontrados después de «converged» y qué tanto usa el equipo la especificación como documentación.

**Por qué no adoptar:** la madurez es media-baja (Thoughtworks la mantiene en «Assess»), la herramienta cambia más rápido que su documentación, cuesta de 4 a 7 veces más, y sus propias compuertas dan una confianza que el experimento demostró que no siempre merece.
**Por qué no esperar ni rechazar:** resuelve un problema real de la migración (el conocimiento y las decisiones que hoy no se escriben), funcionó spec-anchored ante un cambio de requisito, y en un requisito acotado produjo el mejor resultado del experimento.

### c) Criterios para reevaluación futura y aprendizajes aplicables

**Reevaluar dentro de 3 a 6 meses, o antes si ocurre alguno de estos cambios:**
- Thoughtworks mueve Spec Kit o SDD de «Assess» a «Trial» o «Adopt».
- Spec Kit publica versiones etiquetadas estables y su documentación coincide con la herramienta instalada.
- Las compuertas incorporan una revisión de riesgos que no dependa de la spec (seguridad, amenazas), o se puede integrar una de forma sencilla.
- El costo frente al prompt directo baja a 2 veces o menos, o aparece un modo ligero para cambios pequeños.

**Indicadores para decidir al final del piloto:**
- Defectos de seguridad o de lógica encontrados después de «converged»: idealmente cero en los riesgos de la lista de amenazas.
- Horas de revisión por módulo, contra el tiempo que ahorra en documentación y en incorporar a otra persona al módulo.
- Si la especificación se mantiene al día con los cambios (spec-anchored) o se abandona después de la primera versión.

**Aprendizajes aplicables a otras tecnologías emergentes:**
1. **Una compuerta solo verifica lo que alguien escribió que había que verificar.** Toda tecnología que se autoevalúa (cobertura, «converged», checklists) necesita una verificación independiente.
2. **Comparar contra la mejor práctica actual, no contra nada.** El prompt directo con un buen `CLAUDE.md` resultó una base muy fuerte; sin ella, SDD habría parecido mejor de lo que es.
3. **Evaluar a ciegas y verificar por separado:** listas de criterios ocultas para los agentes, escritas antes de ver el resultado, y pruebas corridas fuera de la herramienta. El agente reportó mal sus propias métricas.
4. **Probar el escenario no ideal:** el cambio de requisito ambiguo cambió la conclusión sobre H3. Con solo el caso principal, el análisis habría sido incompleto.
5. **Fijar versiones y registrar todo:** con herramientas que cambian cada semana, un experimento sin versión exacta no se puede reproducir.
6. **Contar todos los costos:** además de los dólares, el límite del plan, las horas de revisión y hasta reanudar una sesión (costó $0.92 solo para tomar una captura).

