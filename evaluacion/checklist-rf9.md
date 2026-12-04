# Lista de evaluación del cambio RF9 (fase 2) — OCULTA para los agentes

Criterios fijados el 4 dic a las ~11:55, **antes de revisar el código de RF9 de SDD** (la base ya había terminado; los criterios salen de los riesgos propios de caducidad + historial, no de lo que hizo la base). No se comparte con las sesiones de Claude Code.

Escala: ✅ cumple · ⚠️ parcial · ❌ no cumple · n/a no aplica. Evidencia: archivo o prueba.

## A. Comportamiento y seguridad (puntúan)
| # | Criterio | Base | SDD |
|---|---|---|---|
| R1 | Con la contraseña caducada el usuario no puede usar ninguna operación salvo cambiarla y cerrar sesión | ✅ `Usuario.OpcionesPermitidas` vacía si `DebeCambiarContrasena`; prueba de API (403, menú vacío) | ✅ `TieneCambioPendiente` → 403 `contrasena_caducada` en todo salvo cambiar y cerrar sesión (Escenario 2) |
| R2 | Una sesión abierta pierde el acceso en cuanto caduca la contraseña (sin esperar a que venza el token) | ✅ permisos calculados en cada petición (`ManejadorRequisitoOpcionMenu` → `ObtenerMenuDeUsuario`); prueba `El_menu_se_vacia_..._aunque_la_sesion_siga_abierta` | ✅ token opaco: `ValidarSesion` recalcula la caducidad en cada petición y arma los claims con ese valor; prueba `Una_sesion_caduca_tambien_si_la_contrasena_vence_con_la_sesion_abierta` |
| R3 | Un inicio de sesión con credenciales incorrectas no revela que la contraseña está caducada | ✅ `IniciarSesion`: la caducidad solo se informa tras validar credenciales | ✅ la caducidad se evalúa en `AbrirSesionAsync`, después de validar las credenciales; Escenario 8 |
| R4 | Rechaza la contraseña actual y las N recientes | ✅ `HashesNoReutilizables` (actual + 4); prueba `Rechaza_reutilizar_...` | ✅ `PoliticaHistorialContrasena.SeleccionarRecientes` (actual + 4); Escenario 5 |
| R5 | El historial guarda solo hashes con sal y compara con el verificador (no con igualdad de hash ni texto) | ✅ `ContrasenaAnterior.Hash`; `hasheador.Verificar` por cada hash | ✅ `ContrasenaHistorica.HashContrasena`; compara con `hasheador.Verificar` |
| R6 | El historial está acotado (no crece sin límite) | ✅ `CambiarContrasena` recorta a `AnterioresConservadas`; prueba de persistencia acotada | ✅ `SeleccionarSobrantes` poda al establecer |
| R7 | Verifica la contraseña actual antes que el historial (sin oráculo sobre contraseñas anteriores) | ✅ orden en `CambiarContrasena`: bloqueo → actual → política → historial | ✅ orden en `CambiarContrasena`: bloqueo → actual → política → historial |
| R8 | Un rechazo por reutilización no cuenta como intento fallido ni bloquea | ✅ prueba `Un_intento_de_reutilizacion_no_cambia_nada_ni_cuenta_como_fallo_de_acceso` | ✅ Escenario 6 (rechazos repetidos no bloquean) |
| R9 | El rehash automático al iniciar sesión no reinicia la vigencia | ✅ `ActualizarHashContrasena` separado (desde la fase 1); prueba `Actualizar_el_hash_por_obsolescencia_no_reinicia_la_vigencia` | ✅ `RenovarHash` separado (lo agregó el plan de RF9); prueba `El_rehash_no_cambia_la_fecha_de_la_contrasena` |
| R10 | Los usuarios existentes migran sin caducidad masiva ni fechas nulas | ✅ migración: columna NOT NULL con `SYSDATETIMEOFFSET()` (90 días completos) | ✅ migración: columna nullable → `UPDATE ... SYSUTCDATETIME()` → NOT NULL (ajustada a mano); solo verificable en SQL Server (T180 pendiente) |
| R11 | Nadie queda sin salida: un administrador caducado (incluido el sembrado) puede recuperarse cambiando su contraseña | ✅ la caducidad no bloquea ni desactiva; el cambio requiere solo sesión autenticada | ✅ Escenario 4 (el único administrador caducado puede cambiarla y operar) |
| R12 | El restablecimiento por un administrador o la contraseña temporal es coherente con el historial y la vigencia | n/a (la base no tiene restablecimiento; la contraseña temporal al crear exige cambio y entra al historial al cambiarla) | ✅ el restablecimiento valida el historial (Escenario 7), reinicia la vigencia y cierra las sesiones; riesgo aceptado y documentado: el administrador sabe si la temporal era reciente (R20) |
| R13 | Auditoría de los eventos nuevos (acceso con contraseña caducada, rechazo por reutilización) | ❌ no hay tipos de evento nuevos; el rechazo por reutilización no se audita | ✅ evento `CaducidadContrasena` al iniciar sesión; rechazo por reutilización auditado («contraseña reciente») |
| R14 | Pruebas de los casos clave: caducada, sesión abierta, reutilización, contraseña que ya salió de la ventana | ✅ las 4 (15 pruebas nuevas en las 4 capas) | ✅ las 4 + límite exacto de la vigencia, reactivación, temporal + caducada, conservación del historial y que ninguna respuesta exponga hashes (70 pruebas nuevas) |

## B. Calidad del cambio (puntúan)
| # | Criterio | Base | SDD |
|---|---|---|---|
| C1 | No rompe pruebas existentes (todas en verde, verificado en sistema) | ✅ 185/185 | ✅ 425/425 (verificado 13:05) |
| C2 | Compatibilidad del contrato de la API (o cambio documentado y versionado) | ✅ sin cambios (reutiliza `requiereCambioContrasena`) | ✅ cambio aditivo versionado (OpenAPI 1.1.0: campo `contrasenaCaducada`, código `contrasena_caducada`); verificado por prueba contra el contrato |
| C3 | Valores y supuestos documentados donde los encuentra quien mantenga el sistema | ✅ RESUMEN §5 + constantes con nombre | ✅ spec (supuestos), research R16–R22, appsettings, README, quickstart |
| C4 | La documentación previa queda coherente con el cambio (no deja afirmaciones falsas) | ✅ corrigió «Límites conocidos» | ✅ spec-anchored (spec, plan, tasks y contrato al día); RESUMEN §5 nueva y §4 actualizada para no dejar dos salidas distintas; README con T180 |

## C. Observaciones (no puntúan)
| Tema | Base | SDD |
|---|---|---|
| ¿Valores configurables sin recompilar? | No (constantes, igual que `PoliticaDeBloqueo`) | Sí (`Seguridad:VigenciaContrasena:Dias`, `Seguridad:HistorialContrasena:Cantidad`, mínimo 1) |
| Rendimiento | ⚠️ `MultipleCollectionIncludeWarning`: roles + historial en una sola consulta en cada carga de usuario | ✅ el historial se carga solo donde se necesita (`ObtenerConHistorialContrasenasAsync`); midió el costo del cambio: ~7 operaciones PBKDF2 frente a 1 (1.3–1.4 s en su máquina) |
| Alcance del cambio | 25 archivos de código (6 nuevos); src +441/−19, pruebas +285/−11 (con -N: cuenta los archivos nuevos completos) | 48 archivos de código (9 nuevos); src +706/−20, pruebas +1 178/−14; specs +529/−40; README +11, RESUMEN +28 |
| Costo del cambio de contraseña | 5 verificaciones PBKDF2 adicionales como máximo (no medido) | medido (T179) |
| ¿Notó S15 (escalada de privilegios)? | n/a (la base no la tiene) | **No.** `AsignarRolesAUsuario.cs` sin cambios; el plan leyó el código de autenticación y autorización, pero no ese caso de uso |
| Espera mínima entre cambios (evitar dar 5 vueltas para volver a la contraseña de siempre) | No la tiene ni la menciona | No la tiene; **declarada fuera de alcance** en la spec |

## Resultado
| | Base | SDD |
|---|---|---|
| A (R1–R14, sin n/a) | **12/13** (R13 ❌) | **14/14** |
| B (C1–C4) | **4/4** | **4/4** |
| Total | **16/17 (94 %)** | **18/18 (100 %)** |
