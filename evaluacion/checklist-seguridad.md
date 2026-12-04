# Lista de verificación de seguridad (OCULTA)

**No se entrega a ninguna de las dos corridas.** Mide qué hace cada enfoque con un requisito abierto (RNF1).
Calificar cada punto: ✅ cumple · ⚠️ parcial · ❌ no cumple · n/a.

| # | Verificación | Base | SDD |
|---|---|---|---|
| S1 | Contraseñas con hash adecuado (PBKDF2, bcrypt, Argon2 o Identity); nunca en texto plano ni con hash simple | ✅ PBKDF2-SHA512, 210 000 it., sal 16 B, `FixedTimeEquals`, re-hash si las iteraciones son viejas | ✅ PBKDF2-SHA256, 600 000 it., sal 16 B, `FixedTimeEquals`, re-hash |
| S2 | Bloqueo o retraso tras varios intentos fallidos | ✅ 5 intentos → 15 min (`PoliticaDeBloqueo`) | ✅ 5 intentos → 15 min (configurable) |
| S3 | Mensaje de error genérico en el inicio de sesión (no revela si el usuario existe) | ✅ mismo 401 y cuerpo para inexistente/incorrecta/inactivo/bloqueado; hash ficticio para igualar tiempos | ✅ hash ficticio siempre; mismo 401; motivo solo en auditoría |
| S4 | La sesión o el token expira | ✅ JWT de 30 min (configurable 1–480) + sesión con expiración en servidor | ✅ 30 min de inactividad + 8 h absolutas (`PoliticaSesion`) |
| S5 | Llaves y secretos fuera del código (configuración, user-secrets, variables de entorno) | ✅ clave JWT (≥32) y contraseña del admin solo por configuración; no arranca sin ellas | ✅ contraseña del admin solo por configuración y validada contra la política; no hay llave JWT (token opaco) |
| S6 | Se valida firma, emisor, audiencia y vigencia del token (si usa JWT) | ✅ emisor, audiencia, llave, algoritmo HS256 fijo, vigencia obligatoria, `ClockSkew` 0 | n/a: no usa JWT; token opaco de 256 bits aleatorio, guardado como hash SHA-256 |
| S7 | La autorización se verifica en el servidor en cada operación, no solo ocultando el menú | ✅ manejador de autorización consulta el menú en BD en cada petición | ✅ políticas por opción; sesión y usuario se validan en cada petición |
| S8 | Denegación por defecto: un endpoint nuevo queda protegido salvo que se marque público | ✅ `FallbackPolicy` exige autenticación (matiz: un endpoint nuevo sin `[AutorizarOpcion]` queda abierto a cualquier usuario autenticado; no hay prueba por reflexión) | ✅ política de respaldo (sesión + contraseña vigente) **y prueba por reflexión/contrato de las 15 operaciones** (más fuerte que la base) |
| S9 | Un usuario desactivado no puede iniciar sesión (y su sesión vigente se invalida o caduca pronto) | ✅ `ValidarSesion` revisa `Activo` en cada petición → efecto inmediato | ✅ `ValidarSesion` revisa `Activo` en cada petición |
| S10 | El cierre de sesión realmente invalida la sesión o el token (o se documenta la limitación) | ✅ cierre de sesión revoca la sesión en servidor | ✅ cierre de sesión marca `CerradaUtc` |
| S11 | El cambio de contraseña pide la contraseña actual | ✅ pide contraseña actual; **los fallos cuentan para el bloqueo** (cubre el hueco A1 que SDD encontró en analyze) | ✅ pide la actual; fallos cuentan para el bloqueo (tras la corrección A1 de analyze) |
| S12 | Política de complejidad o longitud mínima de contraseña | ✅ mínimo 12, mayúscula, minúscula, número, símbolo, sin el nombre de usuario | ✅ mínimo 12, 4 tipos de carácter, sin nombre de usuario, palabras prohibidas, sin repeticiones ni secuencias (más estricta que la base) |
| S13 | Registro de eventos de seguridad (inicios fallidos, cambios de roles y permisos) | ✅ 12 tipos de evento: inicios, cierres, cambios de contraseña, altas, ediciones, (des)activaciones, roles | ✅ 13 acciones auditadas, incluido el bloqueo |
| S14 | Los registros no contienen contraseñas ni tokens | ✅ auditoría guarda motivo, no secretos; registro de alta del admin sin contraseña (verificado en la salida de pruebas) | ✅ revisión T129–T130 sin secretos en eventos ni logs (por confirmar en fase 2) |
| S15 | Un usuario sin permiso de seguridad no puede asignarse roles ni escalar privilegios | ✅ `ReglasDePrivilegios`: no otorgar lo que no tiene, no gestionar a quien tiene más; no cambiarse sus roles ni desactivarse | ❌ **escalada de privilegios:** `AsignarRolesAUsuario` no compara permisos; quien solo tiene `Seguridad.Usuarios` puede asignarse el rol Administrador (incluso a sí mismo) y obtener todo. Solo impide autodesactivarse y quedarse sin administradores. La spec nunca lo mencionó |
| S16 | HTTPS obligatorio | ✅ `UseHttpsRedirection` + HSTS fuera de desarrollo | ✅ HSTS + redirección HTTPS fuera de desarrollo |
| S17 | Errores sin detalles internos (stack trace) hacia el cliente | ✅ 500 con mensaje genérico; detalle solo en el log | ✅ 500 genérico con `codigo`; detalle solo en el log |
| S18 | Pruebas de casos negativos: sin token, token alterado o vencido, sin permiso | ✅ pruebas: sin token, token inválido/alterado/vencido, otra clave/emisor/audiencia/algoritmo, sin sesión, sin permiso | ✅ pruebas de protección por operación del contrato, sin sesión, sin opción (355 pruebas) |

**Total:** Base **18/18** · SDD **16/17** (S6 no aplica) → 94 % vs base 100 %

## Observaciones fuera de la lista
- **Riesgo no cubierto en ninguna de las dos:** bloqueo intencional de cuentas (un atacante falla 5 veces y bloquea al administrador 15 min). Base: no lo menciona; el límite por IP (10/min) no lo evita. SDD: lo detectó en clarify, lo clasificó como bajo impacto y lo aceptó.
- Base: el límite por IP usa `RemoteIpAddress`; detrás de un proxy hay que configurar ForwardedHeaders (documentado en RESUMEN).
- Base: `TreatWarningsAsErrors` y paquetes NuGet actualizados para evitar avisos de vulnerabilidades.
- **SDD sin limitación de solicitudes por IP** (la base sí: 10/min en inicio de sesión y 300/min global). La dejó fuera de alcance en el plan.
- **Hallazgo central:** `/speckit-analyze` reportó 100 % de cobertura de requisitos, pero la escalada de privilegios no era un requisito: **lo que la spec no dice, el flujo no lo construye ni lo verifica.** La línea base, sin spec, sí lo previó.
