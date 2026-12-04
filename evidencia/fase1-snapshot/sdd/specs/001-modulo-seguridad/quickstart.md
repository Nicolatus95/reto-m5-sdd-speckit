# Quickstart: Módulo de seguridad

Guía de validación para comprobar que el módulo funciona de extremo a extremo. No contiene código de
implementación: los contratos están en [contracts/api-seguridad.openapi.yaml](contracts/api-seguridad.openapi.yaml) y
el modelo en [data-model.md](data-model.md).

## Requisitos previos

- SDK de .NET 10 (`dotnet --version` debe mostrar `10.x`).
- Para ejecutar la API: una instancia de SQL Server accesible. **Las pruebas automáticas no la necesitan.**

## 1. Compilar y probar (sin base de datos)

Desde la raíz de la solución:

```powershell
dotnet build
dotnet test
```

**Resultado esperado**: ambos comandos terminan sin errores y sin ningún servidor de base de datos disponible
(constitución IV y puertas de calidad).

## 2. Configurar la API

Valores mínimos (claves descritas en [data-model.md](data-model.md#configuración-sección-seguridad)). La contraseña
inicial **no tiene valor por defecto** y no se guarda en archivos versionados:

```powershell
dotnet user-secrets set "ConnectionStrings:Seguridad" "<cadena de conexión a SQL Server>" --project src/Api
dotnet user-secrets set "Seguridad:AdministradorInicial:Contrasena" "<contraseña que cumpla la política>" --project src/Api
dotnet user-secrets set "Cors:OrigenesPermitidos:0" "<origen del front, p. ej. http://localhost:4200>" --project src/Api
```

En un despliegue las mismas claves se pasan como variables de entorno (`Seguridad__AdministradorInicial__Contrasena`).

```powershell
dotnet run --project src/Api
```

**Resultado esperado**: la API arranca, aplica las migraciones (en desarrollo) y crea el catálogo de opciones, el rol
`Administrador` y el usuario administrador. Si falta la contraseña inicial en un primer arranque, falla con un mensaje
claro.

## 3. Escenarios de validación

Cada escenario enlaza con la historia de la spec. `<token>` es el valor devuelto por el inicio de sesión.

| # | Escenario | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | Primer acceso del administrador (US1, US5) | `POST /api/autenticacion/iniciar-sesion` con el administrador inicial | 200 con token y `debeCambiarContrasena: true` |
| 2 | Cambio pendiente restringe (US5.4) | con ese token, `GET /api/menu` | 403 `cambio_contrasena_requerido` |
| 3 | Cambio de contraseña (US5.1) | `POST /api/autenticacion/cambiar-contrasena`, y luego iniciar sesión de nuevo | 204; la contraseña anterior ya no funciona; el nuevo token tiene `debeCambiarContrasena: false` |
| 4 | Menú completo del administrador (US2.1) | `GET /api/menu` | las 5 opciones del catálogo, sin repeticiones |
| 5 | Rol con permisos parciales (US3) | `POST /api/roles` con `Reportes`; `GET /api/roles/{id}`; `PUT /api/roles/{id}` | 201, 200 y 200; los cambios persisten |
| 6 | Rol duplicado u opción inexistente (US3.3, US3.4) | repetir el nombre; enviar una opción fuera del catálogo | 409 y 400 |
| 7 | Alta con roles (US4.1, US4.3) | `POST /api/usuarios` con dos roles; iniciar sesión con él y `GET /api/menu` | 201; el menú es la unión de ambos roles |
| 8 | Autorización por opción (US2.2, US2.3) | con ese usuario, `GET /api/usuarios`; sin token, `GET /api/menu` | 403 y 401, sin cambios |
| 9 | Permisos en caliente (US2.5, SC-005) | cambiar las opciones de su rol; repetir `GET /api/menu` con el mismo token | el menú refleja el cambio sin volver a iniciar sesión |
| 10 | Desactivar y reactivar (US4.4, US4.5) | `PUT /api/usuarios/{id}` con `activo: false`; usar su token; luego `activo: true` | el token anterior da 401; no puede iniciar sesión; tras reactivar vuelve a poder, con sus roles |
| 11 | Restablecer contraseña (US4.7) | `POST /api/usuarios/{id}/restablecer-contrasena`; iniciar sesión con la temporal | sus sesiones se cierran; el menú da 403 hasta que cambie la contraseña |
| 12 | Cierre de sesión (US1.2) | `POST /api/autenticacion/cerrar-sesion`; reutilizar el token | 204; después, 401 |
| 13 | Credenciales fallidas (US1.3, US1.4) | contraseña incorrecta, usuario inexistente y usuario desactivado | los tres dan el mismo 401 con el mismo cuerpo |
| 14 | Bloqueo temporal (US6.1, SC-006) | 5 intentos fallidos y luego uno con la contraseña correcta | 401 genérico durante 15 min; sin avisar del bloqueo |
| 15 | No quedarse sin administración (FR-031, FR-032) | desactivar al administrador único o a uno mismo; quitarle sus roles | 409 en todos los casos |
| 16 | Datos sensibles (US4.6, SC-007) | revisar respuestas de usuarios y de errores, y la tabla de eventos | sin contraseñas, hashes ni tokens; errores sin trazas |
| 17 | CORS (US6.4) | petición con `Origin` autorizado y con otro | solo el autorizado recibe las cabeceras de CORS |
| 18 | Auditoría (US6.2, SC-008) | revisar `EventosSeguridad` tras los escenarios anteriores | un evento por cada acción relevante, con fecha, actor, acción y resultado |
| 19 | Administración concurrente (FR-031, SC-009, [research.md R9](research.md)) | con dos administradores activos, enviar a la vez la desactivación de cada uno (o el retiro de sus roles) desde la sesión del otro | como máximo una se confirma; la otra responde 409 `conflicto`; queda al menos un administrador activo |

Los escenarios 1–17 están cubiertos por pruebas automáticas de `Api.Pruebas`; el 18 se cubre con `Api.Pruebas`
(`AuditoriaPruebas`), `Infraestructura.Pruebas` y `Aplicacion.Pruebas`, y el 19 con
`Infraestructura.Pruebas` (`AdministracionConcurrentePruebas`: dos contextos sobre la misma fila de control) y con
`Api.Pruebas` (`AdministracionProtegidaPruebas`, secuencial). La carrera real por HTTP solo se puede comprobar contra
SQL Server, por lo que el escenario 19 conserva una verificación manual. Ejecutarlos a mano contra SQL Server sirve
como verificación final del entorno.

## 4. Medición de SC-003 (rendimiento del inicio de sesión)

Con las iteraciones por defecto (`Seguridad:Hash:Iteraciones` = 600 000, PBKDF2-HMAC-SHA256) una verificación de
contraseña tardó entre 69 y 76 ms en una estación de desarrollo Windows 11 (5 mediciones con `HasheadorPbkdf2`). El inicio de sesión hace
una sola verificación (también con usuario inexistente o bloqueado, por la igualdad de tiempos de R4) y la consulta del
menú no calcula ningún hash, por lo que ambos quedan muy por debajo de los 2 s de SC-003. No se midió el recorrido
completo por HTTP con SQL Server: ese dato depende del servidor y debe repetirse en el entorno de despliegue.

## 5. Verificación manual pendiente (T132)

**Estado: pendiente.** Los 19 escenarios de la sección 3 **no se han ejecutado a mano contra una API con SQL Server**:
hacerlo exige crear una base de datos, y no se autorizó crearla durante la implementación. Todo lo demás está
verificado con pruebas automáticas (`dotnet build` y `dotnet test` en verde, sin servidor de base de datos).

Para cerrarla en un entorno con SQL Server:

1. Configurar la API como en la sección 2 y arrancarla con `Seguridad:AplicarMigraciones` = `true` (solo en desarrollo).
2. Recorrer los escenarios 1–19 en orden y anotar aquí cualquier diferencia con el resultado esperado.
3. En el escenario 19, enviar las dos peticiones lo más simultáneas posible (por ejemplo, dos terminales) y repetirlo
   varias veces: es la única carrera que las pruebas automáticas no reproducen por HTTP.
4. Medir el inicio de sesión y la consulta del menú de extremo a extremo (SC-003, sección 4).
5. Marcar T132 como hecha en [tasks.md](tasks.md).

**Diferencias encontradas**: _sin registrar (verificación no ejecutada)._
