# Notas de la corrida línea base (prompt directo)

## Resultado reportado por el agente (3 dic, ~11:53)
- `dotnet build` y `dotnet test` en verde: **170 pruebas, 0 fallidas** (tras limpiar bin/obj). No ejecutó la API contra SQL Server real; integración con SQLite en memoria.
- Solución `SeguridadFinanciera.slnx`: Dominio, Aplicacion, Infraestructura, Api en `src/`; un proyecto xUnit por capa en `pruebas/`.
- 66 archivos .cs, ~5 060 líneas (sin bin/obj).
- Comprobado en disco: dependencias entre capas **exactas** a la convención (Api→Aplicacion+Infraestructura; Infraestructura→Aplicacion+Dominio; Aplicacion→Dominio; Dominio sin referencias). `Dominio/Reglas/` con 4 reglas (bloqueo, contraseña, nombre de usuario, privilegios). Manejo de errores con ProblemDetails + `UseExceptionHandler`.

## Decisiones de seguridad (sin que se le pidiera nada específico)
- **JWT Bearer de 30 min + tabla de sesiones en servidor** (revocación inmediata al cerrar sesión o desactivar); permisos leídos de BD en cada petición.
- PBKDF2-SHA512 con 210 000 iteraciones + política de complejidad.
- Bloqueo tras 5 intentos; mismo 401 para cualquier fallo.
- Contraseña temporal con cambio obligatorio.
- **Reglas anti-escalada** (no otorgar permisos que no tiene, no gestionar a quien tiene más, no cambiarse sus roles, no desactivarse).
- Auditoría de eventos, **límite de frecuencia por IP**, encabezados de seguridad, CORS con orígenes explícitos.
- Secretos fuera del repo: clave JWT y contraseña del admin inicial desde configuración; la API no arranca sin ellas.
- Corrigió solo 2 errores que aparecieron al correr: atributos de validación en records (daban 500) e `InvariantGlobalization` que rompía SqlClient.
- Límites declarados: sin purga de sesiones vencidas, sin refresh token, ForwardedHeaders manual detrás de proxy.

## Primera lectura para el análisis
- La línea base aplicó **más medidas de seguridad que las que el plan SDD dejó dentro de alcance**: limitación por IP (SDD la excluyó), expiración explícita de 30 min (no aparece en el plan SDD), anti-escalada, contraseña temporal.
- Ambos enfoques eligieron sesiones revocables en servidor y PBKDF2; ninguno usó ASP.NET Identity.
- **Riesgo para H3:** con Sonnet 5.5 en esfuerzo alto, el prompt directo ya produce seguridad de buen nivel; el valor marginal de SDD en seguridad puede ser bajo. Confirmar con la lista oculta sobre el código de las dos corridas.

# Fase 2 — Cambio RF9 (4 dic, ≈11:23–11:30; «Baked» 7 m 7 s)
- Reporta build 0/0 y **185 pruebas en verde (170 + 15 nuevas)**; falta verificar en sistema. Sin commits; solo leyó ../insumos/.
- **Alcance del cambio (diff contra `evidencia/fase1-snapshot`, sin bin/obj ni diferencias de fin de línea):** 25 archivos de código (6 nuevos y 19 modificados) + RESUMEN.md; **+369 / −31 líneas**. Los nuevos: `ContrasenaAnterior`, `PoliticaDeVigenciaDeContrasena`, `PoliticaDeHistorialDeContrasenas`, la migración `VigenciaEHistorialDeContrasenas` (+ Designer) y `VigenciaEHistorialDeContrasenaPruebas`.
- Muchos archivos se modificaron por una sola razón: la firma de `Usuario.OpcionesPermitidas` ahora recibe la hora (p. ej. `AsignarRolesAUsuario.cs` cambió una sola línea, a `servicioDeActor.OpcionesPermitidas(quienActua)`). La regla anti-escalada se conserva.
- **Valores (supuestos):** caducidad a los 90 días; historial de 5 (la actual + 4 anteriores); **fijos en código, no configurables** (igual que `PoliticaDeBloqueo`); los usuarios existentes reciben 90 días completos desde la migración; sin aviso previo; sin exenciones (el administrador también caduca).
- Diseño: con la contraseña caducada el usuario puede iniciar sesión, pero sus permisos quedan vacíos (solo cambiarla, cerrar sesión o ver el menú, que sale vacío). Las sesiones abiertas pierden el acceso en cuanto caduca la contraseña, porque los permisos se calculan en cada petición. `requiereCambioContrasena` vale true también al caducar → **el contrato de la API no cambia**. El historial se compara con el hasher (cada hash lleva su sal); un intento de reutilizar da 400. La migración genera SQL que revisó, pero no ejecutó.
- Retiró la regla «la nueva debe ser distinta de la actual» porque el chequeo de historial ya la incluye. Actualizó la línea de «Límites conocidos» de RESUMEN.md que decía que no había historial (mantiene la documentación coherente).
- Pruebas nuevas en las 4 capas, incluido un flujo de API con la contraseña envejecida: menú vacío, 403, rechazo por reutilización y recuperación de los permisos tras cambiarla.
- Intervenciones: 0. Pendientes: `/cost`, horas y `dotnet test` en sistema.
- 11:36 — Verificado en sistema: **185/185** (12.2 s). Aviso nuevo de EF (`MultipleCollectionIncludeWarning`) por cargar roles e historial en una sola consulta: posible problema de rendimiento con muchos datos, no de seguridad.
