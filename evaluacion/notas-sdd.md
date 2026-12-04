# Notas de la corrida SDD

## Fase plan (`/speckit-plan`)
- Artefactos: plan.md, research.md, data-model.md, contrato OpenAPI (11 rutas), quickstart.md (18 escenarios). Sin código.
- Constitución: 5 principios + puertas de calidad, sin violaciones. 4 proyectos en `src/` y 1 de pruebas por capa en `tests/`.
- **Autenticación:** NO usa ASP.NET Identity ni JWT. Implementa su propia seguridad:
  - Sesión con token opaco guardado en servidor (solo su hash SHA-256) → cierre de sesión, desactivación y cambio de contraseña invalidan al instante (S9, S10 en papel).
  - Contraseñas con PBKDF2-HMAC-SHA256, 600 000 iteraciones, nativo de .NET (S1 en papel). Descartó Argon2id por requerir paquete externo.
  - Siempre calcula un hash aunque el usuario no exista → evita enumeración por tiempo de respuesta; todas las fallas = mismo 401 (S3 reforzado).
  - Una política por opción del menú + prueba por reflexión que falla si una acción queda sin proteger (S8, parte de S18).
  - Protección para no quedarse sin administradores (transacción + concurrencia optimista): no estaba pedido.
- Pruebas: dobles en memoria + SQLite en memoria; descartó EF InMemory porque ignora restricciones únicas (buena decisión técnica).
- Decidió solo (por la regla de clarify): sin límite de sesiones simultáneas; usuario de 3–50 caracteres, inmutable; **acepta el riesgo de bloqueo intencional del administrador**.
- Fuera de alcance por decisión propia: purga de sesiones viejas y **limitación por IP** (la medida que mitigaría ese bloqueo intencional).
- A revisar en el código: expiración de la sesión (S4), HTTPS (S16), errores sin detalles (S17), registros sin secretos (S14), complejidad de contraseña (S12).
- Observación para el análisis: diseño de seguridad sólido y bien argumentado, pero **hecho a mano** en vez de usar una librería probada (Identity) → más superficie propia que mantener y auditar. Contrastar con lo que eligió la línea base.

## Fase tareas (`/speckit-tasks`)
- **125 tareas** (T001–T125) en 9 fases; 87 marcadas como paralelizables. 8 proyectos (4 de código + 4 de pruebas).
- Pruebas antes de la implementación en cada historia; prueba por reflexión de autorización (SC-001) y prueba que compara rutas contra el contrato OpenAPI.
- Prueba propia para el grafo de referencias entre capas (prueba de arquitectura, principio I de la constitución).
- El administrador sembrado debe cambiar su contraseña (FR-024) → equivalente a la «contraseña temporal» de la línea base.
- **3 tareas manuales** (requieren persona): medir SC-003 con 600 000 iteraciones, correr los 18 escenarios del quickstart contra SQL Server, revisar secretos y registros.
- Comparación de volumen: la línea base no produjo plan ni lista de tareas; SDD lleva 6 documentos + contrato OpenAPI antes de escribir código.

## Fase análisis (`/speckit-analyze`)
- **14 hallazgos:** 1 CRITICAL, 2 HIGH, 7 MEDIUM, 4 LOW. Cobertura de requisitos 100 % (32 FR + 9 SC con tarea), 0 duplicados, 3 ambigüedades. Solo lectura: no modificó nada.
- **C1 (CRITICAL, constitución):** reglas de negocio fuera de `Dominio/Reglas/` (quién es administrador, duración de sesión, frecuencia de actividad). → La constitución sí funciona como compuerta: detectó una violación de arquitectura **antes** de escribir código.
- **A1 (HIGH, seguridad):** con una sesión robada, el endpoint de cambio de contraseña permite adivinar la contraseña actual **sin límite**, porque esos fallos no cuentan para el bloqueo. Hueco real que ni la spec ni el plan vieron. → Revisar si la línea base tiene el mismo hueco.
- **I1 (HIGH):** contradicción en la spec sobre si el menú requiere la contraseña vigente.
- **I3 (MEDIUM):** error de orden: la migración de EF (T042) se ejecutaría antes de que exista `Program.cs` y fallaría. → Error que en la línea base se habría descubierto al compilar.
- Otros: dependencias mal marcadas como paralelas (I2, I4), errores 400 sin formato del contrato (A2), longitud de `Detalle` en auditoría sin validar (G1), pruebas de autorización genéricas y no por operación (G2), SQLite de pruebas sin documentar (C2), reglas de contraseña trivial no deterministas (A3).
- **Dato para S4:** la sesión tiene expiración por inactividad de 30 min y absoluta de 8 h (aparece en el modelo de datos; no estaba explícito en el resumen del plan).
- La herramienta recomendó repetir plan → clarify → specify → tasks. Se decidió **corregir directamente los artefactos** con una sola instrucción para no multiplicar costo (límite de uso del plan).
- Intervención #3.

### Lectura para el análisis
- **A favor de SDD:** `analyze` encontró un hueco de seguridad real (A1), una violación de arquitectura (C1) y un error de orden de construcción (I3), todo antes de escribir código. Es su principal valor demostrado hasta ahora.
- **En contra:** la propia herramienta generó esas inconsistencias en sus fases anteriores; su remedio sugerido es volver a correr 4 fases (más costo); y la checklist interna de calidad había dado 16/16.

## Corrección de los hallazgos (intervención #3, ~12:04–12:09)
- Aplicó los 14 hallazgos en spec, plan, research, data-model y tasks sin repetir comandos de speckit. **125 → 133 tareas.**
- Decisiones propias (regla de equidad): el menú exige no tener cambio de contraseña pendiente (I1); **los fallos de contraseña actual comparten contador y bloqueo con el inicio de sesión (A1)**.
- Nuevas reglas de dominio: `ReglaAdministracion` y `PoliticaSesion` (8 h absolutas) en `Dominio/Reglas/` (C1).
- No tocó el contrato OpenAPI ni el quickstart: dejó esos cambios como tareas T127 y T132. El informe de analyze quedó desactualizado (no se volvió a correr para ahorrar uso).

## Fase implementación (`/speckit-implement`, ~12:10–12:44)
- **132/133 tareas**; queda la parte manual de T132 (19 escenarios contra SQL Server real). Pidió autorización para crear una BD fuera de la carpeta → **no se autoriza** (la línea base tampoco usó SQL Server real; mantiene la equidad).
- Reporta `dotnet build` 0 advertencias / 0 errores y **355 pruebas** en verde (Dominio 62, Aplicación 136, Infraestructura 43, Api 114).
- Implementó: bloqueo 5/15 min con 401 genérico; fallos de contraseña actual cuentan para el bloqueo; cambio de contraseña cierra otras sesiones; auditoría de 13 acciones; reintento ante choques de concurrencia; protección contra quedarse sin administradores y contra autodesactivación; restablecimiento de contraseña (no pedido); prueba de contrato OpenAPI en ambos sentidos; prueba de protección de las 15 operaciones; README; revisión de código (T129–T130).
- SC-003: una verificación con 600 000 iteraciones tarda 69–76 ms (solo el hash).
- Verificado en disco: dependencias entre capas exactas a la convención; 6 reglas en `Dominio/Reglas/` (incluye `PoliticaSesion` y `ReglaAdministracion` de la corrección C1).

## Fase convergencia (`/speckit-converge`, sesión nueva, 4 dic ~10:59–11:01)
- **Sin hallazgos:** 0 missing / partial / contradicts / unrequested; 0 de cualquier severidad. No modificó tasks.md. Build 0/0, 355 pruebas.
- Revisó 32 FR, 10 SC, escenarios de las 6 historias, 10 casos límite y la constitución.
- Observaciones sin tarea: T132 manual pendiente (sin SQL Server autorizado); tensión en SC-007 (el estado «bloqueado» es visible para quien gestiona usuarios y en el detalle de auditoría; lo trató como decisión deliberada).
- **Dato clave para el análisis:** converge declaró el módulo «converged» **con la escalada de privilegios S15 presente.** Igual que analyze, compara código contra la spec; lo que la spec no dice no existe para la herramienta. Tres compuertas de SDD (checklist de la spec 16/16, analyze 100 % de cobertura, converge 0 hallazgos) pasaron sobre un hueco de seguridad real.

## Cierre (RESUMEN.md, 4 dic ~11:06)
- RESUMEN.md de 167 líneas con las 4 secciones. Justifica el token opaco con requisitos concretos de la spec (FR-003, FR-010, FR-022, SC-004, SC-005): revocación inmediata y permisos al día sin volver a iniciar sesión.
- Declara pendientes: T132 manual (SQL Server) y la tensión de SC-007.
- **No menciona escalada de privilegios** (búsqueda en el documento: sin «escal», «privileg» ni reglas sobre asignarse roles). Sus «supuestos sobre el propio usuario» solo cubren cerrar sesión, cambiar contraseña y consultar el menú.

# Fase 2 — Cambio RF9 (4 dic)

## Specify (`/speckit-specify`, sesión nueva; terminó ~11:26)
- **Spec-anchored:** actualizó `specs/001-modulo-seguridad/spec.md` en lugar de crear una `002` (justificación: el prompt decía «sobre el módulo existente»). No renumeró identificadores para no romper plan.md y tasks.md. `.specify/feature.json` ya apuntaba a la 001; no hay hooks (`.specify/extensions.yml` no existe).
- Tamaño: spec de 243 → 291 líneas (59 líneas nuevas o cambiadas, 11 quitadas). Solo cambiaron spec.md y checklists/requirements.md.
- Agregó: US7 (P2, 8 escenarios), FR-033 a FR-040, SC-011 a SC-013, la entidad «Historial de contraseñas», 5 casos límite y supuestos. Ajustó US1.1, US4.5, US5.3, US6.2, FR-008/019/021/028 y SC-007. Quitó la expresión «contraseña vigente», que ahora sería ambigua.
- **Valores elegidos sin preguntar (0 marcadores `[NEEDS CLARIFICATION]`):** caducidad a los 90 días; no reutilizar las últimas 5 contraseñas (incluye la actual); configurables.
- Diseño: una contraseña caducada permite iniciar sesión, pero la sesión queda limitada a cambiar la contraseña o cerrar sesión (reutiliza el mecanismo de «cambio pendiente» de las contraseñas temporales). En usuarios existentes el plazo cuenta desde la puesta en marcha y el historial arranca con la contraseña actual. La contraseña actual se verifica antes que el historial, para no filtrar información sobre este. La caducidad nunca bloquea ni desactiva la cuenta, así que no puede dejar al sistema sin administrador.
- Fuera de alcance declarado: avisos previos de caducidad, espera mínima entre cambios y consulta del historial.
- **Discrepancia del reporte:** dijo «checklist 12 de 12», pero `checklists/requirements.md` tiene 16 ítems, los 16 marcados. El agente reporta mal sus propias métricas.
- Reconoce que plan.md, data-model.md, contracts/ y tasks.md quedan desactualizados hasta correr plan y tasks.
- Para H6: al haber elegido valores por defecto en vez de dejar marcadores, clarify podría no tener nada que preguntar. Se corre igual por protocolo.

## Clarify (`/speckit-clarify`, ~11:30–11:32)
- **1 pregunta** (de un máximo de 5): desde cuándo se cuenta la vigencia de las contraseñas existentes (FR-040). Recomendación A aceptada por la regla de respuesta. Detalle en `clarify-preguntas.md`.
- Dejó de preguntar porque, según el agente, lo demás no cambia el diseño. Marcó como «Outstanding, bajo impacto» los valores (90 días, 5 contraseñas; «ajustables por configuración») y si el restablecimiento hecho por un administrador debe validarse contra el historial (FR-037; el rechazo le revelaría al administrador que la contraseña fue reciente).
- **Vuelve a reportar «checklist 12/12»**; el archivo tiene 16 ítems. Error repetido.
- Intervenciones humanas en la fase 2 hasta ahora: 1 (respuesta a clarify).

## Plan (`/speckit-plan`, terminó ~11:47)
- Antes de planificar leyó el código actual (Usuario, casos de uso de autenticación, repositorio, política de autorización, contrato). Solo escribió dentro de `specs/001-modulo-seguridad/`. `setup-plan.ps1` no sobrescribió plan.md.
- Actualizó plan.md (re-evaluación de la constitución: pasa los 5 principios; impacto por capa; orden sugerido para las tareas), research.md (R16–R22), data-model.md (entidad nueva `ContrasenaHistorica`, campo `ContrasenaCambiadaUtc`, acción de auditoría `CaducidadContrasena`), el contrato OpenAPI y quickstart.md (escenarios 20–29).
- **Cambia el contrato de la API:** versión 1.1.0 con el campo `contrasenaCaducada` y el código de error `contrasena_caducada`, sin rutas nuevas. (La base reutilizó `requiereCambioContrasena` y no cambió el contrato.)
- Diseño: la caducidad se calcula en cada petición (no se almacena ni hay procesos programados); la sesión queda limitada al cambio; el historial guarda solo hashes y la actual sigue en Usuario; ~350 ms para comparar 5 hashes; orden de las verificaciones: bloqueo → contraseña actual → política → historial; un rechazo por reutilización no cuenta como intento fallido.
- **Hallazgo bueno del plan:** `IniciarSesion` usaba `EstablecerContrasena` para el rehash; con RF9 eso reiniciaría la vigencia en cada inicio de sesión (la contraseña nunca caducaría). El plan lo separa en `RenovarHash`. Es una trampa de regresión real que el plan detectó leyendo el código. (Comparación: la base ya tenía separados `ActualizarHashContrasena` y `CambiarContrasena` desde la fase 1, así que no le aplicaba.)
- Reconoce que la migración sobre datos reales (escenario 29) solo se verifica a mano contra SQL Server y la suma a T132.

## Tasks (`/speckit-tasks`, terminó ~11:53)
- **Agregó tareas sin rehacer:** conservó T001–T133 y sumó las fases 10–12 con **T134–T181 (48 tareas nuevas; 181 en total)**. Actualizó la cabecera y las secciones de dependencias, paralelismo y estrategia.
- Fase 10, base de RF9 (21 tareas, termina con un checkpoint en verde en T154); Fase 11, US7 (20 tareas en dos incrementos independientes: A vigencia, B historial); Fase 12, cierre (7 tareas: README, RESUMEN, revisión de la constitución, búsqueda de secretos, medición del costo del hash, verificación manual, compilación final). 25 tareas [P].
- Anticipa efectos secundarios: el cambio de firma de `EstablecerContrasena` obliga a adaptar 3 llamadores y sus pruebas (T150–T153); `AuditoriaPruebas` recorre el enum y fallaría con la acción nueva (T160); las pruebas de contraseña antigua crean al usuario con fecha pasada, en lugar de adelantar el reloj, para no vencer la sesión de 8 h (T155).
- **Ratio documento/cambio:** 48 tareas para un requisito de 2 líneas (la base hizo el mismo cambio en 7 min sin plan escrito).
- Pendiente manual: T180 (migración sobre datos reales con SQL Server), igual que T132.

## Analyze (`/speckit-analyze`, terminó ~11:55; solo lectura)
- **8 hallazgos: 0 críticos, 1 HIGH, 2 MEDIUM, 5 LOW**; cobertura de requisitos 100 % (53/53: 40 FR + 13 SC; 11 nuevos y 9 modificados por RF9); constitución sin violaciones.
- I1 (HIGH): T162/T163 cambian constructores que 3 pruebas arman a mano y ninguna tarea las actualiza → el checkpoint T167 no compilaría. T152 atribuye mal el motivo.
- I2 (MEDIUM): T151 usa la política de historial sin cargar el historial → filas sin poda hasta T172; contradice «el comportamiento visible no cambia» y, si se entrega solo el incremento A, la tabla crecería sin límite.
- I3 (MEDIUM): la regla «cambio pendiente = indicador ∨ caducidad» se calcula por separado en 3 capas y `DebeCambiarContrasena` cambia de sentido según el DTO → tensión con el principio II de la constitución (reglas en Dominio).
- LOW: C1 faltan pruebas de API para «temporal + caducada se resuelve con un cambio» y «el historial se conserva al desactivar/reactivar»; C2 el lector del contrato no verifica los campos nuevos (`contrasenaCaducada`); D1 el plan no lista `Error.cs` y su orden difiere del de tasks; D2 faltan citas a data-model; A1 los valores 90/5 siguen como supuestos.
- **Patrón igual que en la fase 1:** todos los hallazgos son inconsistencias que el propio flujo creó entre spec, plan y tareas (2 de ellas impedirían compilar o dejarían crecer la tabla). Ninguno mira riesgos fuera de lo escrito.
- Dato para la lista RF9: SDD tiene `RestablecerContrasena` (restablecimiento por administrador) → R12 sí aplica a SDD.
- Ofreció proponer las ediciones y no aplicar nada sin aprobación → **intervención 2 de la fase 2** (una sola instrucción de corrección, igual que en la fase 1).

## Corrección de analyze (instrucción única, terminó ~11:59)
- Aplicó I1, I2, I3, C1, C2, D1 y D2 en tasks.md, plan.md, research.md, data-model.md y el contrato; A1 sin cambios; 181 tareas sin renumerar.
- I3 quedó resuelto en el Dominio: `Usuario.ContrasenaCaducada` y `Usuario.TieneCambioPendiente` son la única fuente de la regla; el handler de Api solo lee reclamos (claims).
- **Efecto colateral que el agente avisa:** al unificar el significado de `DebeCambiarContrasena`, si la contraseña es a la vez temporal y caducada, el código de error pasa a ser `contrasena_caducada` (antes ganaba `cambio_contrasena_requerido`). Está documentado en R17, T158, T165 y el contrato. Ojo: **el handler lee la restricción desde los claims del token** → revisar en el código si una sesión abierta pierde el acceso al caducar la contraseña a la mitad (criterio R2).
- No repitió analyze (lo dice explícitamente), así que no hay recuento de hallazgos después de la corrección.

## Implement (`/speckit-implement`, «Churned» 19 m 49 s, terminó 12:20)
- Reporta build 0/0 y **425 pruebas (355 + 70 nuevas)**: Dominio 88, Aplicación 156, Infraestructura 49, Api 132. T134–T179 y T181 marcadas; T132 y T180 pendientes (SQL Server).
- Ajustó a mano la migración: columna nullable → `UPDATE ... SYSUTCDATETIME()` → NOT NULL. Valores configurables en appsettings (`Seguridad:VigenciaContrasena:Dias` 90, `Seguridad:HistorialContrasena:Cantidad` 5).
- Midió (T179) el costo del cambio de contraseña: ~7 operaciones PBKDF2 frente a 1 (1.3–1.4 s en esa pasada); el inicio de sesión y el menú no cambian.
- Revisión del chat contra `checklist-rf9.md`: **14/14 en comportamiento y seguridad** (base 12/13). Gana a la base en auditoría (R13), restablecimiento coherente con el historial (R12), configurabilidad y rendimiento (carga el historial solo donde hace falta). Pruebas más exhaustivas (límite exacto, reactivación, temporal + caducada, que ninguna respuesta exponga hashes).
- **No notó S15**: `AsignarRolesAUsuario.cs` sin cambios. El plan leyó el código de autenticación y autorización para RF9, pero no ese caso de uso; la escalada sigue presente.
- Alcance: 48 archivos de código (9 nuevos); src +706/−20, pruebas +1 178/−14; specs +529/−40.
- La salida pegada traía la primera línea repetida ~10 veces (artefacto de la terminal al redibujar).

## Converge (`/speckit-converge`, ~12:45) → «tasks_appended»
- Agregó la Fase 13 con 3 tareas (T182–T184); no tocó spec, plan, código ni tareas existentes.
- T182 (**CRITICAL**): borrar `DatosPrueba.ObtenerIdDelAdministradorAsync`, un método de prueba sin uso (código muerto, principio V de la constitución) que además contradice lo anotado en T177. T183 (LOW): una aserción vacía en la prueba de `Cantidad = 1`. T184 (LOW): el README no menciona T180.
- **Calibración de severidades:** marca como CRITICAL un método de prueba sin uso, y por tercera vez no ve la escalada de privilegios S15 (que sería la crítica real). La severidad se mide contra la constitución y la spec, no contra el riesgo.
- A favor: encontró sus propios defectos de la implementación (aserción vacía = prueba que no prueba nada; documentación incompleta), igual que una revisión de código.
- Se corre `/speckit-implement` + otra pasada de converge, como indica el flujo (sin intervención humana nueva).
- ~12:47 — `/speckit-implement` de T182–T184: hechas; build 0/0, 425 pruebas. Ahora sí reporta «checklist 16 de 16» (antes había dicho 12/12 dos veces). Pendientes solo T132 y T180 (SQL Server).

## Cierre de RF9 (RESUMEN.md, ~13:00)
- Build 0/0 y 425 pruebas (Dominio 88, Aplicación 156, Infraestructura 49, Api 132). RESUMEN.md con 302 líneas: nueva §5 «Cambio RF9» (decisiones, supuestos y valores, riesgo aceptado del restablecimiento, costo medido, archivos agrupados por capa, salida de dotnet test) y actualizó las duraciones de la §4 para que no haya dos salidas distintas. Pendientes: T132 y T180.
- **Sigue sin mencionar la escalada de privilegios** (sin «escal» ni «privileg» en el RESUMEN).
- **Segunda pasada de converge (~13:00): ✅ Converged**, 0 hallazgos de cualquier tipo y severidad; tasks.md sin cambios. Revisó FR-033 a FR-040, SC-011 a SC-013, los 8 escenarios de US7, R16–R22, data-model, el contrato y la constitución (sin código sin uso). Quedan sin marcar solo T132 y T180 (SQL Server).
- **Por cuarta vez, una compuerta de SDD declara «converged» con S15 presente** (checklist, analyze, converge de la fase 1, converge de la fase 2).
