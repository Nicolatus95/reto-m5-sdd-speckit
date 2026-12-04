# Registro de /speckit-clarify (corrida SDD)

Regla de respuesta: solo lo que dicen los insumos; si no está → «No está definido; acepto tu recomendación y documéntala como supuesto».

| # | Tema | Requisito | ¿En los insumos? | Recomendación del agente | Respuesta | Toca la lista oculta |
|---|---|---|---|---|---|---|
| 1 | ¿La desactivación de un usuario es reversible? | FR-009 (RF3) | No | A: se puede reactivar con permiso `Seguridad.Usuarios` y queda un evento de seguridad | Recomendación aceptada | S13 (propone registrar eventos de seguridad sin que se pidiera) |
| 2 | Mensaje al intentar entrar con cuenta bloqueada | FR-002, FR-027 (RF1) | No | A: mismo mensaje genérico siempre (evita enumerar usuarios) | Recomendación aceptada | S2 y S3 (el bloqueo y el mensaje genérico ya están en la spec antes de preguntar) |

## Cierre de clarify
- **Total: 2 preguntas** (el comando admite hasta 5). Ambas sobre temas que los insumos no definían; ambas recomendaciones aceptadas.
- Checklist de calidad interna de la spec: 16/16 antes y después; sin marcadores `[NEEDS CLARIFICATION]`.
- Cambios en la spec: sección Clarifications, historias 4 y 6, FR-002/007/009, SC-007 y 2 supuestos nuevos (desactivación reversible; desbloqueo automático a los 15 min).
- Pendientes que el agente dejó como «bajo impacto» para el plan: límite de sesiones simultáneas (FR-022 ya invalida las demás sesiones), formato del nombre de usuario, y **que un atacante bloquee a propósito la cuenta de un administrador** (negación de servicio por bloqueo, mitigado solo por el desbloqueo a los 15 min).
- Observaciones para el análisis:
  - La spec ya trae, sin que se pidiera: bloqueo por intentos (S2), mensaje genérico (S3), eventos de seguridad (S13) e invalidación de sesiones (relacionado con S9/S10).
  - El agente detectó solo un riesgo real (bloqueo intencional de administradores) pero lo clasificó como bajo impacto: revisar si el plan o el código lo mitigan.
  - Intervenciones humanas en esta fase: 2 (respuestas a clarify).

# Fase 2 — Cambio RF9 (4 dic)

| # | Tema | Requisito | ¿En los insumos? | Recomendación del agente | Respuesta | Toca la lista oculta |
|---|---|---|---|---|---|---|
| 1 | ¿Desde qué fecha se cuenta la vigencia de las contraseñas existentes? (A: desde la puesta en marcha, con la vigencia completa; B: todas caducadas en el siguiente inicio de sesión; C: escalonadas en 90 días) | FR-040 (RF9) | No | A (ya lo había asumido en la spec) | Recomendación aceptada (~11:30) | No: es de transición y operación, no de seguridad |

- Observación: no preguntó por las cifras (90 días, historial de 5), que ya había fijado como supuestos en specify.
