# Módulo de seguridad

API REST de seguridad para un sistema financiero interno: inicio y cierre de sesión, menú por opciones,
administración de roles y usuarios, bloqueo temporal de cuentas, vigencia e historial de contraseñas y registro de
eventos de seguridad.

- Especificación, plan y contrato: [`specs/001-modulo-seguridad/`](specs/001-modulo-seguridad/)
- Contrato de la API: [`api-seguridad.openapi.yaml`](specs/001-modulo-seguridad/contracts/api-seguridad.openapi.yaml)
- Guía de validación: [`quickstart.md`](specs/001-modulo-seguridad/quickstart.md)

## Requisitos

- SDK de .NET 10 (`dotnet --version` debe mostrar `10.x`).
- Para **ejecutar** la API: una instancia de SQL Server accesible.
- Para **compilar y probar**: nada más. Las pruebas no necesitan servidor de base de datos.

## Estructura

| Proyecto | Responsabilidad |
|---|---|
| `src/Dominio` | Entidades y reglas de negocio puras (contraseñas, bloqueo, sesiones, permisos, administración). |
| `src/Aplicacion` | Casos de uso y abstracciones de persistencia y seguridad. |
| `src/Infraestructura` | EF Core con SQL Server, repositorios, hash de contraseñas y generación de tokens. |
| `src/Api` | Controladores, autenticación por token opaco, autorización por opción de menú y manejo de errores. |
| `tests/*.Pruebas` | xUnit por capa, más pruebas de arquitectura y de contrato. |

Las dependencias van en un solo sentido: `Dominio` ← `Aplicacion` ← `Infraestructura` y `Api`. Una prueba lo verifica.

## Compilar y probar

```powershell
dotnet build
dotnet test
```

Ambos comandos deben terminar sin errores ni advertencias (las advertencias se tratan como errores).

## Configuración

Los valores por defecto están en `src/Api/appsettings.json`. Lo que es secreto **no** se guarda en archivos
versionados: se pasa con `dotnet user-secrets` en desarrollo o con variables de entorno en un despliegue.

| Clave | Obligatoria | Notas |
|---|---|---|
| `ConnectionStrings:Seguridad` | Sí | Cadena de conexión a SQL Server. |
| `Seguridad:AdministradorInicial:Contrasena` | Sí, en el primer arranque | Debe cumplir la política de contraseñas. Sin valor por defecto. |
| `Cors:OrigenesPermitidos` | Sí, si hay un front web | Lista de orígenes autorizados. Vacía, ningún origen puede consumir la API desde un navegador. |
| `Seguridad:AplicarMigraciones` | No | `true` solo en desarrollo; en otros entornos las migraciones se aplican aparte. |
| `Seguridad:VigenciaContrasena:Dias` | No | Días que dura una contraseña antes de caducar. Por defecto `90`; mínimo `1`. |
| `Seguridad:HistorialContrasena:Cantidad` | No | Contraseñas recientes que no se pueden repetir, contando la actual. Por defecto `5`; mínimo `1`. |

**Migración `RF9_VigenciaHistorialContrasenas`**: añade la fecha del último cambio de contraseña a cada usuario y la
tabla del historial. Los usuarios que ya existen empiezan su vigencia en el momento de aplicarla, así que ninguno
caduca de golpe; la primera caducidad llega `Seguridad:VigenciaContrasena:Dias` días después.

Otras claves de `Seguridad` (longitud mínima de contraseña, intentos y duración del bloqueo, inactividad y duración
máxima de la sesión, iteraciones del hash) están descritas en
[`data-model.md`](specs/001-modulo-seguridad/data-model.md#configuración-sección-seguridad).

Desarrollo, con `dotnet user-secrets`:

```powershell
dotnet user-secrets set "ConnectionStrings:Seguridad" "<cadena de conexión>" --project src/Api
dotnet user-secrets set "Seguridad:AdministradorInicial:Contrasena" "<contraseña que cumpla la política>" --project src/Api
dotnet user-secrets set "Cors:OrigenesPermitidos:0" "<origen del front>" --project src/Api
```

Despliegue, con variables de entorno (doble guion bajo en lugar de `:`):

```powershell
$env:ConnectionStrings__Seguridad = "<cadena de conexión>"
$env:Seguridad__AdministradorInicial__Contrasena = "<contraseña>"
$env:Cors__OrigenesPermitidos__0 = "<origen del front>"
```

## Ejecutar la API

```powershell
dotnet run --project src/Api
```

Al arrancar, en desarrollo aplica las migraciones y crea el catálogo de opciones de menú, el rol `Administrador` y el
usuario administrador inicial, que **debe cambiar su contraseña** antes de poder usar cualquier otra operación.

## Cómo se usa

1. `POST /api/autenticacion/iniciar-sesion` devuelve un token opaco.
2. Las demás operaciones llevan la cabecera `Authorization: Bearer <token>`.
3. `GET /api/menu` devuelve las opciones a las que el usuario tiene acceso; la API exige el mismo permiso en cada
   operación (`403` si falta).
4. Si la contraseña caducó, el inicio de sesión se acepta pero la sesión solo puede cambiar la contraseña o cerrar
   sesión (`usuario.contrasenaCaducada` en la respuesta; el resto de operaciones responden `403 contrasena_caducada`).
   Una contraseña nueva no puede repetir ninguna de las recientes (`400` en `contrasenaNueva`).
El detalle de cada operación, sus respuestas y sus códigos de error está en el contrato OpenAPI.

## Verificación pendiente

Los escenarios del quickstart no se han ejecutado a mano contra SQL Server: ni los originales (tarea T132 de
`tasks.md`) ni los de RF9, en particular el escenario 29, el cambio del esquema sobre usuarios existentes (tarea T180,
que solo se puede comprobar así). Las pruebas automáticas sí pasan. Los pasos para cerrarlas están en
[`quickstart.md`](specs/001-modulo-seguridad/quickstart.md#5-verificación-manual-pendiente-t132).
