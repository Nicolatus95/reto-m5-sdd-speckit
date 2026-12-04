# Investigación · Spec-Driven Development con GitHub Spec Kit

Base para la sección 2 del reporte («Evaluación inicial de la tecnología»). Fecha de corte: 3 dic 2026.
Las citas textuales van entre comillas y en el idioma original; el resto es paráfrasis.

---

## 2a. Fuentes consultadas y calidad de la información

| # | Fuente | Tipo | Fecha | Calidad / sesgo |
|---|---|---|---|---|
| F1 | GitHub Blog — *Spec-driven development with AI: Get started with a new open source toolkit* | Anuncio oficial del fabricante | sep 2025 | Primaria pero **promocional**: describe beneficios y casos ideales, no límites |
| F2 | Microsoft Developer Blog — *Diving Into Spec-Driven Development With GitHub Spec Kit* (Den Delimarsky) | Guía técnica de un ingeniero del equipo | 15 sep 2025 | Técnica y útil, pero del mismo grupo empresarial (GitHub/Microsoft) |
| F3 | Documentación oficial de Spec Kit (github.github.com/spec-kit) | Documentación | consultada dic 2026 | Primaria; **parcialmente desactualizada** frente a la versión instalada (ver hallazgos propios) |
| F4 | Birgitta Böckeler — *Understanding Spec-Driven-Development: Kiro, spec-kit, and Tessl* (martinfowler.com) | Análisis práctico independiente (Thoughtworks) | 15 oct 2025 | **Alta**: prueba real de las herramientas y crítica explícita; algo antigua para lo rápido que cambia |
| F5 | Thoughtworks Technology Radar — *Spec-driven development* (técnica) | Evaluación de consultora | nov 2025 | Alta; anillo **Assess** (explorar, no adoptar) |
| F6 | Thoughtworks Technology Radar — *GitHub Spec Kit* (herramienta) | Evaluación con equipos reales, sobre todo en código existente | abr 2026 | **Alta**; anillo **Assess**; incluye problemas encontrados |
| F7 | Piskala — *Spec-Driven Development: From Code to Contract in the Age of AI Coding Assistants* (arXiv 2602.00180) | Artículo académico (preprint, sin revisión por pares) | ene 2026 | Media-alta: buen marco conceptual, poca evidencia empírica |
| F8 | InfoWorld — *4 cutting-edge tools for spec-driven development* (Martin Heller) | Prensa técnica | may 2026 | Media: panorama comparativo de Kiro, Spec Kit, Tessl y Zenflow |
| F9 | Visual Studio Magazine — *GitHub Spec Kit takes off as antidote to piecemeal vibe coding* | Prensa técnica | may 2026 | Media: recoge declaraciones del mantenedor principal |
| F10 | Scrum.org — *Spec-driven Development Isn't Waterfall – Unless You're Using It That Way* | Opinión de practicante | may 2026 | Media: experiencia personal, argumento equilibrado |
| F11 | Anthropic — *How we built our multi-agent research system* y *Building multi-agent systems: when and how* | Fabricante del modelo | jun 2025 / ene 2026 | Primaria; útil para costo en tokens de flujos con muchos pasos |
| F12 | Material del curso, M5 S2 D1 (tecnología #1 de corto plazo) y S2 D2 (marco adoptar/pilotear/esperar/rechazar) | Material académico | 2026 | Marco de evaluación; presenta SDD de forma optimista |

**Valoración general:** hay mucha información, pero **casi toda es de opinión o de los fabricantes**. No encontré
estudios controlados que comparen SDD contra prompts directos con métricas de calidad. La evidencia
independiente más sólida (F4, F6) coincide en que funciona pero tiene un costo de revisión alto y
aristas en la práctica. Esto justifica hacer el experimento propio en lugar de confiar en la promoción.

---

## 2b. Evaluación de madurez, aplicabilidad y complejidad

### Madurez — **media-baja (emergente, en cambio rápido)**
- **Señales a favor:** proyecto abierto de GitHub desde sep 2025, ya pasó la versión 1.0; la documentación
  oficial reporta más de 106 mil estrellas, más de 200 colaboradores y 30 integraciones con agentes (F3).
  Microsoft ya tiene un módulo de capacitación en Learn. Cumple las 5 señales de «corto plazo» del marco del
  curso (F12).
- **Señales en contra:**
  - Thoughtworks lo mantiene en **Assess** tanto la técnica (nov 2025) como la herramienta (abr 2026): «vale la
    pena explorar», no adoptar (F5, F6).
  - La propia definición de SDD «sigue cambiando» (F4, F5).
  - Interfaz inestable, comprobada en la instalación (ver hallazgos propios).
  - El mantenedor principal lo describe con una analogía honesta: el agente es «a very capable intern … but
    it's still an intern» (F9).

### Aplicabilidad a mi problema — **alta en teoría, por comprobar**
- GitHub lo recomienda para proyectos nuevos y para agregar funciones a sistemas existentes, y también para
  **modernizar sistemas heredados**: capturar la lógica de negocio en una spec, diseñar una arquitectura nueva
  y regenerar (F1). Encaja con la fábrica de generación de C# y la migración desde Xailer.
- Funciona con Claude Code, que ya es la herramienta principal del equipo (F1, F3), así que no obliga a
  cambiar de agente.
- La **constitución** coincide con lo que ya hago en `CLAUDE.md` (arquitectura en capas, convenciones);
  Thoughtworks reporta que una constitución útil incluye alcance, dominio, versiones, estándares y estructura
  del repositorio (F6).
- **Duda:** según F4, en tareas medianas (3–5 puntos) el flujo completo fue excesivo frente a programar con IA
  directamente. Un módulo de seguridad de 8 requisitos está en ese rango.

### Complejidad de implementación — **baja para instalar, media-alta para adoptar**
- Instalar es sencillo (`uv tool install` + `specify init`) y no requiere servicios externos.
- Lo costoso es el proceso: 7–9 comandos por función, varios documentos por revisar y criterio para saber
  cuánto detalle técnico poner en la spec (F4).
- Para un equipo mixto (desarrolladores de legacy y nuevos), exige aprender a escribir y revisar specs; F6 dice
  que el mayor valor lo obtienen ingenieros con prácticas sólidas de arquitectura y código limpio.

### Alternativas consideradas
- **Kiro (AWS):** IDE basado en Code OSS y CLI propios, con flujo requisitos → diseño → tareas (F5, F8).
  Descartado para el reto porque cambia el agente y el modelo, y la comparación ya no aislaría al proceso.
- **Tessl:** apuesta por *spec-as-source* (solo se mantiene la spec), pero es el más atrasado (F8).
- **Modo plan de Claude Code:** es lo que uso hoy. El mantenedor de Spec Kit sugiere que el modo plan basta
  para trabajos puntuales y que Spec Kit vale cuando importa la trazabilidad (F9) → esa es justo la hipótesis
  que pruebo.

---

## 2c. Limitaciones y riesgos que no menciona la promoción oficial

| # | Limitación / riesgo | Fuente |
|---|---|---|
| L1 | **Es *spec-first*, no *spec-anchored*:** crea una rama por spec, lo que sugiere que la spec vive un cambio y no toda la vida de la función, pese a que GitHub promete specs «vivas» | F4 |
| L2 | **Carga de revisión:** genera muchos archivos markdown, repetitivos y largos; revisar specs puede costar más que revisar código | F4, F6 |
| L3 | **El agente no siempre obedece:** ignoró notas propias y duplicó clases existentes, o aplicó un artículo de la constitución más allá de lo pedido. Las plantillas dan una **falsa sensación de control** | F4 |
| L4 | **Instrucciones que crecen sin control:** agregar contexto en cada iteración termina en *context rot* | F6 |
| L5 | **Código defensivo innecesario** y salida verbosa | F6 |
| L6 | **No determinista:** la misma spec no garantiza el mismo código; los críticos señalan que puede heredar la rigidez del desarrollo dirigido por modelos (MDD) más la incertidumbre del LLM | F4 |
| L7 | **Riesgo de «cascada con markdown»:** si se intenta escribir la spec perfecta antes de programar, regresan los problemas del waterfall; el aprendizaje que surge al construir se pierde | F10 |
| L8 | **Costo:** más pasos = más tokens; los sistemas con varios pasos o agentes consumen varias veces más que una interacción directa | F11 |
| L9 | **No es una garantía de calidad:** una spec mala genera código malo con apariencia de rigor. En seguridad, lo que la spec no dice explícitamente puede quedar fuera (hipótesis H3 del experimento) | inferencia propia, a probar |
| L10 | **Datos y propiedad intelectual:** el flujo manda requisitos, arquitectura y código al proveedor del modelo; en un sistema regulado (CONSAR) debe usarse una cuenta empresarial con términos de datos aprobados | contexto propio |

### Hallazgos propios durante la instalación (3 dic 2026)
- La versión que instala la guía oficial (`specify-cli 1.4.8.dev0`, desde `main`, commit `9a5f602`) **no acepta la
  opción `--ai`** que siguen usando tutoriales y documentación; ahora es `--integration`.
- Los comandos cambiaron de `/speckit.specify` a skills `/speckit-specify` y apareció `/speckit-converge`.
- El propio `init` avisa que **se deprecará el soporte de PowerShell 5.1** en la siguiente versión.
- El propio `init` advierte que la carpeta `.claude/` puede contener **credenciales** y recomienda excluirla de git.
- **Conclusión:** para reproducir resultados hay que fijar la versión exacta; la documentación no alcanza el ritmo
  de los cambios.

---

## 1c. Expectativas iniciales (hipótesis medibles para el experimento)

| # | Hipótesis | Cómo se comprueba |
|---|---|---|
| H1 | SDD cumple **más requisitos funcionales** (RF1–RF8) que la línea base | revisión manual contra `requisitos.md` |
| H2 | SDD respeta **mejor la arquitectura** (dependencias entre capas, `Dominio/Reglas/`) gracias a la constitución | referencias de los `.csproj` y estructura |
| H3 | SDD obtiene **más puntos en la lista de seguridad**, porque `clarify` obliga a decidir lo ambiguo | `checklist-seguridad.md` (18 puntos) |
| H4 | SDD **cuesta más**: 2 a 3 veces el tiempo y los tokens de la línea base | `/cost` y reloj |
| H5 | SDD deja **mejor trazabilidad** (decisiones y supuestos escritos) | artefactos `spec.md`, `plan.md`, `tasks.md` frente a `RESUMEN.md` |
| H6 | Ante un **cambio de requisito**, SDD actualiza spec y código de forma consistente; la línea base lo parchea sin documentar | escenario no ideal, fase 2 |

---

## Referencias
- F1: https://github.blog/ai-and-ml/generative-ai/spec-driven-development-with-ai-get-started-with-a-new-open-source-toolkit/
- F2: https://developer.microsoft.com/blog/spec-driven-development-spec-kit/
- F3: https://github.github.com/spec-kit/
- F4: https://martinfowler.com/articles/exploring-gen-ai/sdd-3-tools.html
- F5: https://www.thoughtworks.com/radar/techniques/spec-driven-development
- F6: https://www.thoughtworks.com/radar/languages-and-frameworks/github-spec-kit
- F7: https://arxiv.org/abs/2602.00180
- F8: https://www.infoworld.com/article/4171332/four-cutting-edge-tools-for-spec-driven-development.html
- F9: https://visualstudiomagazine.com/articles/2026/05/12/github-spec-kit-takes-off-as-antidote-to-piecemeal-vibe-coding.aspx
- F10: https://www.scrum.org/resources/blog/spec-driven-development-isnt-waterfall-unless-youre-using-it-way
- F11: https://www.anthropic.com/engineering/multi-agent-research-system · https://claude.com/resources/articles/building-multi-agent-systems-when-and-how-to-use-them
