# Modelo de datos: Módulo de seguridad

**Feature**: `001-modulo-seguridad` | **Fecha**: 2026-12-03 | **Actualizado**: 2026-12-04 (cambio RF9; lo nuevo va marcado con RF9)

Los nombres siguen la constitución V: el dominio en español, los términos técnicos del framework en inglés. Todos
los instantes son `DateTime` en UTC. Los identificadores son `Guid`, salvo el código de la opción de menú.

## Entidades

### Usuario (`Dominio/Entidades/Usuario`)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | Guid | clave |
| `NombreUsuario` | texto (3–50) | formato: letras, dígitos, `.`, `_`, `-`; inmutable tras el alta (FR-005) |
| `NombreUsuarioNormalizado` | texto | mayúsculas invariantes; **índice único** |
| `NombreCompleto` | texto (1–150) | obligatorio, editable |
| `HashContrasena` | texto | formato versionado de R3; nunca sale de la capa de aplicación (FR-025) |
| `Activo` | bool | `true` al alta; reversible (FR-009) |
| `DebeCambiarContrasena` | bool | `true` para el administrador inicial y tras un restablecimiento (FR-008, FR-024). No refleja la caducidad, que se calcula (RF9, R16) |
| `ContrasenaCambiadaUtc` | DateTime | RF9: instante en que se estableció la contraseña actual (alta, cambio propio o restablecimiento). Obligatorio; la migración lo rellena en usuarios existentes con la hora de la migración (FR-040, R21). El rehash de R3 no lo modifica |
| `IntentosFallidos` | int | suma los fallos de inicio de sesión y de confirmación de la contraseña actual al cambiarla; reinicia con un inicio de sesión o un cambio de contraseña exitosos, o al vencer el bloqueo (FR-027) |
| `BloqueadoHastaUtc` | DateTime? | `null` si no hay bloqueo |
| `CreadoUtc` | DateTime | |
| `Version` | int | token de concurrencia optimista; se incrementa en cada actualización |
| `Roles` | conjunto de `Rol` | relación muchos a muchos mediante `UsuarioRol` |
| `HistorialContrasenas` | conjunto de `ContrasenaHistorica` | RF9: contraseñas anteriores, como máximo `Cantidad - 1` (R18). No se carga salvo en cambio y restablecimiento de contraseña |

Comportamientos del dominio: `Desactivar`, `Reactivar`, `RegistrarIntentoFallido`, `RegistrarInicioExitoso`,
`EstablecerContrasena(hash, exigirCambio, ahoraUtc, politicaHistorial)` (RF9: mueve la contraseña actual al historial,
poda las más antiguas y fija `ContrasenaCambiadaUtc`), `RenovarHash(hash)` (RF9: solo sustituye el hash por el rehash de R3,
sin tocar la fecha ni el historial), `ContrasenaCaducada(politica, ahoraUtc)` y
`TieneCambioPendiente(politica, ahoraUtc)` (RF9: indicador persistente o caducidad; única fuente de este cálculo, R17),
`AsignarRoles`.

**Transiciones de estado**

```text
Activo ──Desactivar──▶ Desactivado ──Reactivar──▶ Activo
  │  (cierra todas sus sesiones)       (conserva roles y contraseña)
  └─ 5 fallos consecutivos ─▶ Bloqueado (15 min) ──vence──▶ Activo con contador en 0
```

El bloqueo es ortogonal a `Activo`: un usuario desactivado no inicia sesión aunque no esté bloqueado.

**Vigencia de la contraseña (RF9)**, también ortogonal a `Activo` y al bloqueo:

```text
Vigente ──ahora > ContrasenaCambiadaUtc + vigencia──▶ Caducada ──cambio propio exitoso──▶ Vigente (fecha nueva)
Vigente ──restablecimiento por administrador──▶ Vigente con DebeCambiarContrasena (fecha nueva)
```

Un usuario con la contraseña caducada **conserva** `Activo` y no queda bloqueado: solo se limita a cambiar la
contraseña o cerrar sesión (FR-034, FR-035). Estar caducada o tener `DebeCambiarContrasena` produce la misma
limitación y un único cambio resuelve ambas causas. Un usuario desactivado cuya contraseña caduca conserva su fecha
y su historial al reactivarse.

### ContrasenaHistorica (`Dominio/Entidades/ContrasenaHistorica`) — RF9

Contraseña anterior de un usuario, solo para impedir su reutilización (FR-037, FR-039). Nunca sale de `Dominio` y
`Aplicacion` y no tiene DTO.

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | Guid | clave |
| `UsuarioId` | Guid | FK a `Usuario`; índice compuesto con `EstablecidaUtc` |
| `HashContrasena` | texto (≤ 500) | mismo formato versionado de R3; sin contraseña en claro |
| `EstablecidaUtc` | DateTime | instante en que esa contraseña se estableció |

Las contraseñas recientes de un usuario son su `HashContrasena` actual más estas filas. Con `Cantidad` = 5 hay como
máximo 4 filas por usuario: al establecer una contraseña nueva, la actual entra aquí y se descartan las más
antiguas hasta quedar `Cantidad - 1` (R18). Solo se escriben mediante `Usuario.EstablecerContrasena`.

### Rol (`Dominio/Entidades/Rol`)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | Guid | clave |
| `Nombre` | texto (1–100) | obligatorio |
| `NombreNormalizado` | texto | **índice único** (FR-011) |
| `Opciones` | conjunto de `OpcionMenu` | al menos una; solo del catálogo (FR-014) |
| `Version` | int | token de concurrencia optimista |

Los roles no se desactivan ni se eliminan (supuesto de la spec).

### OpcionMenu (`Dominio/Entidades/OpcionMenu`)

| Campo | Tipo | Reglas |
|---|---|---|
| `Codigo` | texto | clave; uno de `Catalogos`, `Operaciones`, `Reportes`, `Seguridad.Usuarios`, `Seguridad.Roles` |
| `Nombre` | texto | descripción para mostrar |

Catálogo fijo, sembrado con la migración y de solo lectura desde la API (FR-015, FR-023). Las constantes de los
códigos viven en el dominio y son la única fuente que usan las políticas de autorización.

### Sesion (`Dominio/Entidades/Sesion`)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | Guid | clave |
| `UsuarioId` | Guid | FK a `Usuario`; índice |
| `HashToken` | texto | SHA-256 del token (R1); **índice único**; el token en claro no se guarda |
| `InicioUtc` | DateTime | |
| `UltimaActividadUtc` | DateTime | se actualiza como máximo una vez por minuto (R2) |
| `ExpiraUtc` | DateTime | inicio + duración absoluta (8 h) |
| `CerradaUtc` | DateTime? | `null` mientras esté abierta |
| `MotivoCierre` | enum? | `CierreVoluntario`, `UsuarioDesactivado`, `ContrasenaCambiada`, `ContrasenaRestablecida` |

Una sesión es válida si `CerradaUtc` es nulo, no ha superado `ExpiraUtc`, la inactividad es menor a 30 min y el
usuario está activo (`PoliticaSesion`).

**Transiciones**: `Abierta ─▶ Cerrada` (por los motivos anteriores) y `Abierta ─▶ Vencida` (se evalúa al consultar;
no hay proceso que la marque).

### EventoSeguridad (`Dominio/Entidades/EventoSeguridad`)

Solo inserción (FR-028).

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | Guid | clave |
| `FechaUtc` | DateTime | índice |
| `ActorUsuarioId` | Guid? | `null` si el actor no existe (intento con usuario inexistente) |
| `ActorNombreUsuario` | texto | nombre presentado solo si cumple el formato; si no, `(formato inválido)` (R13) |
| `Accion` | enum | ver tabla siguiente |
| `Resultado` | enum | `Exitoso`, `Fallido`, `Rechazado` |
| `ObjetivoId` | Guid? | usuario, rol o sesión afectado |
| `Detalle` | texto (≤ 200)? | sin contraseñas ni tokens; el caso de uso que lo escribe lo trunca a 200 |

Acciones: `InicioSesion`, `Bloqueo`, `CierreSesion`, `CambioContrasena`, `RestablecimientoContrasena`,
`AltaUsuario`, `EdicionUsuario`, `DesactivacionUsuario`, `ReactivacionUsuario`, `AsignacionRoles`, `AltaRol`,
`EdicionRol`, `RechazoPorPermiso`, `CaducidadContrasena` (RF9: inicio de sesión que queda limitado por contraseña
caducada, R22). Las acciones y los resultados se guardan como texto, por lo que el valor nuevo no requiere migrar datos.

### ControlAdministracion (técnica, `Infraestructura`)

Fila única con un token de concurrencia que se actualiza en toda operación que pueda reducir el número de
administradores (R9). No es una entidad de negocio y no sale por la API.

## Tablas de relación

- `UsuarioRol (UsuarioId, RolId)`: clave compuesta; borrado en cascada desde `Usuario` y desde `Rol`.
- `RolOpcion (RolId, OpcionCodigo)`: clave compuesta; FK al catálogo, sin cascada desde `OpcionMenu`.

## Reglas de validación (origen en la spec)

| Regla | Requisito | Dónde |
|---|---|---|
| Nombre de usuario con formato y único sin distinguir mayúsculas | FR-005 | `ReglaNombreUsuario` + índice único |
| Nombre de rol único | FR-011 | índice único + comprobación en el caso de uso |
| Opciones de un rol dentro del catálogo y al menos una | FR-014 | caso de uso `AltaRol` / `EditarRol` |
| Política de contraseñas | FR-026 | `PoliticaContrasena` |
| Contraseña nueva distinta de la actual | US5.3 | absorbida por la regla del historial, que incluye la actual (R19) |
| Contraseña caducada si `ahora > ContrasenaCambiadaUtc + vigencia` | FR-033, FR-034 | `PoliticaVigenciaContrasena` (RF9) |
| La nueva no coincide con la actual ni con las `Cantidad - 1` anteriores; la poda del historial | FR-037, FR-038 | `PoliticaHistorialContrasena` (RF9), orquestada por `CambiarContrasena` y `RestablecerContrasena` |
| La caducidad no desactiva ni bloquea la cuenta, y no se revela sin credenciales correctas | FR-035 | `IniciarSesion` solo la evalúa tras verificar el hash; `ValidarSesion` solo restringe (RF9) |
| El historial nunca sale por la API ni por los registros | FR-039 | sin DTO ni campo de salida; pruebas de contrato y de auditoría (RF9) |
| Permisos efectivos = unión de las opciones de los roles | FR-017 | `CalculoPermisos` |
| No desactivar al último administrador ni a uno mismo | FR-031, FR-032 | `ReglaAdministracion` (`Dominio/Reglas`), orquestada con transacción por `ProtectorAdministracion` (R9) |
| Contraseñas nunca en respuestas ni registros | FR-025 | DTO de salida sin campo de contraseña; pruebas de contrato |

## Configuración (sección `Seguridad`)

| Clave | Valor por defecto | Requisito |
|---|---|---|
| `PoliticaContrasena:LongitudMinima` | 12 | FR-026 |
| `Bloqueo:IntentosMaximos` / `Bloqueo:DuracionMinutos` | 5 / 15 | FR-027 |
| `Sesion:InactividadMinutos` / `Sesion:DuracionMaximaHoras` | 30 / 8 | FR-004 |
| `Hash:Iteraciones` | 600000 | FR-025 |
| `VigenciaContrasena:Dias` | 90 (mínimo 1) | FR-033 (RF9) |
| `HistorialContrasena:Cantidad` | 5 incluida la actual (mínimo 1) | FR-037 (RF9) |
| `AdministradorInicial:NombreUsuario` / `NombreCompleto` | `admin` / `Administrador` | FR-023 |
| `AdministradorInicial:Contrasena` | sin valor por defecto; obligatoria al primer arranque | FR-024 |
| `AplicarMigraciones` | `true` en desarrollo | R10 |
| `Cors:OrigenesPermitidos` | lista vacía | FR-030 |
| `ConnectionStrings:Seguridad` | sin valor por defecto | |
