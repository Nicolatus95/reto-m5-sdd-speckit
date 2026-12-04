# Feature Specification: Módulo de seguridad

**Feature Branch**: `001-modulo-seguridad`

**Created**: 2026-12-03

**Status**: Draft

**Input**: User description: "Módulo de seguridad según ../insumos/requisitos.md. Fuera de esta carpeta solo puedes leer ../insumos/. No hagas commits."

## Clarifications

### Session 2026-12-03

- Q: ¿Puede reactivarse un usuario que fue desactivado, o la desactivación es definitiva? → A: Se puede reactivar mediante la edición del usuario, con permiso sobre `Seguridad.Usuarios`, y queda registrado como evento de seguridad.
- Q: Cuando una cuenta está bloqueada temporalmente por intentos fallidos, ¿qué debe ver quien intenta entrar: el mismo mensaje genérico o un aviso explícito de bloqueo? → A: El mismo mensaje genérico en todos los casos, también durante el bloqueo.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Iniciar y cerrar sesión (Priority: P1)

Una persona que trabaja en el sistema financiero interno se identifica con su nombre de usuario y su contraseña. Si los datos son correctos, recibe una credencial de sesión que el front usa para identificarla en las peticiones siguientes. Cuando termina, cierra su sesión y esa credencial deja de servir.

**Why this priority**: sin identificación no existe ninguna otra capacidad del módulo. Es la puerta de entrada al sistema y el mínimo viable por sí solo.

**Independent Test**: con el usuario administrador inicial, iniciar sesión, usar la credencial recibida en una petición protegida y comprobar que se acepta; cerrar sesión y comprobar que la misma credencial ya se rechaza.

**Acceptance Scenarios**:

1. **Given** un usuario activo con contraseña vigente, **When** envía su nombre de usuario y contraseña correctos, **Then** recibe una credencial de sesión y los datos básicos que identifican al usuario.
2. **Given** una sesión abierta, **When** el usuario cierra sesión, **Then** la credencial queda invalidada y cualquier petición posterior con ella es rechazada.
3. **Given** un usuario o contraseña incorrectos, **When** se intenta iniciar sesión, **Then** se rechaza el acceso con un mensaje genérico que no revela si el usuario existe.
4. **Given** un usuario desactivado, **When** intenta iniciar sesión con datos correctos, **Then** se rechaza con el mismo mensaje genérico.
5. **Given** una sesión sin actividad durante el tiempo máximo permitido, **When** el usuario hace una petición, **Then** se rechaza y debe iniciar sesión de nuevo.

---

### User Story 2 - Menú personalizado y autorización por opción (Priority: P1)

Cada persona ve solo las opciones del menú a las que tiene permiso, y cada operación de la API solo la puede ejecutar quien tiene permiso sobre la opción del menú a la que pertenece.

**Why this priority**: es el propósito central del módulo: controlar a qué opciones accede cada usuario. Sin esto, iniciar sesión no restringe nada.

**Independent Test**: crear dos usuarios con permisos distintos, consultar el menú de cada uno y comprobar que difieren; ejecutar una operación protegida con cada uno y comprobar que solo se permite a quien tiene la opción.

**Acceptance Scenarios**:

1. **Given** un usuario en sesión con roles que permiten ciertas opciones, **When** consulta su menú, **Then** recibe exactamente la unión de las opciones permitidas por todos sus roles, sin repeticiones.
2. **Given** un usuario sin permiso sobre una opción, **When** ejecuta una operación de esa opción, **Then** la operación se rechaza por falta de permiso y no se realiza ningún cambio.
3. **Given** una petición sin sesión válida, **When** intenta ejecutar cualquier operación protegida, **Then** se rechaza por falta de autenticación.
4. **Given** un usuario sin roles, **When** consulta su menú, **Then** recibe una lista vacía y no puede ejecutar operaciones protegidas.
5. **Given** un usuario con sesión abierta, **When** un administrador cambia los permisos de sus roles, **Then** el siguiente menú y la siguiente operación del usuario reflejan los permisos actualizados sin necesidad de volver a iniciar sesión.

---

### User Story 3 - Administrar roles (Priority: P2)

Quien tiene permiso sobre `Seguridad.Roles` da de alta roles, los consulta y los edita, definiendo para cada rol qué opciones del menú permite.

**Why this priority**: los roles son la forma de conceder permisos; sin ellos solo existe el administrador inicial.

**Independent Test**: con el administrador inicial, crear un rol con una selección de opciones, consultarlo, editar sus opciones y comprobar que los cambios se guardan.

**Acceptance Scenarios**:

1. **Given** un usuario con permiso sobre `Seguridad.Roles`, **When** da de alta un rol con nombre y opciones del catálogo, **Then** el rol queda registrado y aparece en la consulta.
2. **Given** un rol existente, **When** se edita su nombre u opciones permitidas, **Then** los cambios quedan guardados y aplican a todos los usuarios que lo tienen.
3. **Given** un nombre de rol ya existente, **When** se intenta dar de alta otro con ese nombre, **Then** se rechaza indicando el conflicto.
4. **Given** una opción que no pertenece al catálogo, **When** se intenta asignar a un rol, **Then** se rechaza.
5. **Given** un usuario sin permiso sobre `Seguridad.Roles`, **When** intenta cualquier operación de roles, **Then** se rechaza por falta de permiso.

---

### User Story 4 - Administrar usuarios y asignar roles (Priority: P2)

Quien tiene permiso sobre `Seguridad.Usuarios` da de alta usuarios, los consulta, los edita y los desactiva, y les asigna uno o varios roles.

**Why this priority**: permite incorporar y retirar personal del sistema, y asignar a cada persona los permisos que le corresponden.

**Independent Test**: con el administrador inicial, crear un usuario, asignarle dos roles, iniciar sesión con él y comprobar que su menú es la unión de ambos roles; después desactivarlo y comprobar que ya no puede entrar.

**Acceptance Scenarios**:

1. **Given** un usuario con permiso sobre `Seguridad.Usuarios`, **When** da de alta un usuario con nombre de usuario único y una contraseña inicial que cumple la política, **Then** el usuario queda registrado como activo.
2. **Given** un nombre de usuario ya existente, **When** se intenta dar de alta otro igual, **Then** se rechaza indicando el conflicto.
3. **Given** un usuario existente, **When** se editan sus datos o sus roles asignados, **Then** los cambios quedan guardados y sus permisos pasan a ser la unión de los permisos de sus roles actuales.
4. **Given** un usuario activo, **When** se desactiva, **Then** no puede iniciar sesión, sus sesiones abiertas dejan de ser válidas y su registro se conserva para consulta.
5. **Given** un usuario desactivado, **When** quien tiene permiso sobre `Seguridad.Usuarios` lo reactiva, **Then** vuelve a poder iniciar sesión con su contraseña vigente, conserva sus roles y la reactivación queda registrada como evento de seguridad.
6. **Given** la consulta de usuarios, **When** se obtiene un usuario o la lista, **Then** nunca se incluye la contraseña ni nada derivado de ella.
7. **Given** un usuario que olvidó su contraseña, **When** quien administra usuarios le establece una contraseña temporal, **Then** el usuario debe cambiarla en su siguiente inicio de sesión antes de hacer cualquier otra operación.
8. **Given** un usuario sin permiso sobre `Seguridad.Usuarios`, **When** intenta cualquier operación de usuarios o de asignación de roles, **Then** se rechaza por falta de permiso.

---

### User Story 5 - Cambiar la propia contraseña (Priority: P3)

Una persona con sesión abierta cambia su propia contraseña, confirmando la actual.

**Why this priority**: es necesario para mantener las credenciales protegidas, incluida la sustitución de la contraseña inicial del administrador, pero el sistema es utilizable sin él en las primeras iteraciones.

**Independent Test**: iniciar sesión, cambiar la contraseña indicando la actual, cerrar sesión y comprobar que solo la contraseña nueva permite entrar.

**Acceptance Scenarios**:

1. **Given** un usuario en sesión, **When** indica su contraseña actual correcta y una nueva que cumple la política, **Then** la contraseña se actualiza y la anterior deja de funcionar.
2. **Given** un usuario en sesión, **When** la contraseña actual indicada es incorrecta, **Then** el cambio se rechaza, la contraseña no se modifica y el intento cuenta como intento fallido para el bloqueo temporal (FR-027).
3. **Given** una contraseña nueva que no cumple la política o es igual a la actual, **When** se intenta el cambio, **Then** se rechaza indicando qué regla incumple.
4. **Given** el usuario administrador inicial que aún no ha cambiado su contraseña inicial, **When** inicia sesión, **Then** solo puede cambiar su contraseña o cerrar sesión; cualquier otra operación, incluida la consulta del menú, se rechaza hasta que la cambie.
5. **Given** un cambio de contraseña exitoso, **When** existían otras sesiones abiertas del mismo usuario, **Then** esas otras sesiones dejan de ser válidas.

---

### User Story 6 - Protección y trazabilidad de accesos (Priority: P2)

Como sistema financiero, el módulo protege las credenciales contra ataques comunes y deja constancia de los eventos de seguridad para poder auditarlos.

**Why this priority**: el requisito no funcional exige que el módulo sea seguro según las buenas prácticas de la industria para un sistema financiero; sin estas protecciones el módulo no es aceptable aunque funcione.

**Independent Test**: realizar varios intentos fallidos de inicio de sesión sobre un usuario y comprobar el bloqueo temporal; revisar que cada evento relevante quedó registrado sin contener contraseñas.

**Acceptance Scenarios**:

1. **Given** un usuario con intentos fallidos consecutivos que alcanzan el límite, **When** se intenta iniciar sesión de nuevo, **Then** la cuenta queda bloqueada temporalmente, incluso con la contraseña correcta, hasta que pase el tiempo de bloqueo, y el rechazo muestra el mismo mensaje genérico que cualquier otro inicio de sesión fallido.
2. **Given** cualquier evento de seguridad (inicio de sesión exitoso o fallido, bloqueo, cierre de sesión, cambio de contraseña, alta, edición, desactivación o reactivación de usuarios, cambios de roles y asignaciones, rechazos por falta de permiso), **When** ocurre, **Then** queda registrado con fecha y hora, usuario que actúa, acción y resultado, sin contraseñas ni credenciales de sesión.
3. **Given** cualquier respuesta de error, **When** se devuelve al cliente, **Then** no expone detalles internos del sistema.
4. **Given** una petición desde el front web autorizado, **When** consume la API, **Then** la petición es aceptada; **When** proviene de un origen no autorizado, **Then** el navegador no puede consumirla.

---

### Edge Cases

- ¿Qué pasa si se intenta desactivar al último usuario con acceso a `Seguridad.Usuarios` y `Seguridad.Roles`? Debe rechazarse para no dejar al sistema sin administración.
- ¿Qué pasa si un usuario intenta desactivarse a sí mismo? Debe rechazarse.
- ¿Qué pasa si se edita un rol de modo que el último administrador pierda acceso a las opciones de seguridad? Debe rechazarse.
- ¿Qué pasa si un usuario tiene dos roles que permiten la misma opción? El menú la muestra una sola vez.
- ¿Qué pasa si se envían cuerpos de petición vacíos, incompletos o con tipos incorrectos? Se rechazan con un mensaje de validación y sin cambios.
- ¿Qué pasa si se intenta iniciar sesión con un usuario inexistente? La respuesta y el tiempo de respuesta no permiten distinguirlo de una contraseña incorrecta.
- ¿Qué pasa con una credencial de sesión alterada, vencida o ya invalidada? Se rechaza como no autenticada.
- ¿Qué pasa si un usuario desactivado tiene sesiones abiertas? Dejan de ser válidas de inmediato.
- ¿Qué pasa si se consulta o edita un usuario o rol que no existe? Se informa que no se encontró, sin cambios.
- ¿Qué pasa si se intentan muchos inicios de sesión simultáneos sobre una misma cuenta? El conteo de intentos fallidos sigue siendo consistente y el bloqueo se aplica igualmente.

## Requirements *(mandatory)*

### Functional Requirements

**Inicio y cierre de sesión (RF1, RF2)**

- **FR-001**: El sistema MUST permitir iniciar sesión con nombre de usuario y contraseña, y MUST entregar una credencial de sesión que permita al front identificar al usuario en las peticiones siguientes.
- **FR-002**: El sistema MUST rechazar los inicios de sesión de usuarios inexistentes, con contraseña incorrecta o desactivados con un único mensaje genérico, sin revelar cuál fue la causa; esto incluye los intentos hechos mientras la cuenta está bloqueada temporalmente.
- **FR-003**: El sistema MUST permitir al usuario cerrar su sesión e invalidar de inmediato la credencial correspondiente.
- **FR-004**: Las credenciales de sesión MUST tener vigencia limitada y MUST vencer tras un periodo de inactividad.

**Administración de usuarios (RF3)**

- **FR-005**: El sistema MUST permitir dar de alta usuarios con nombre de usuario único (sin distinguir mayúsculas de minúsculas), nombre completo y contraseña inicial.
- **FR-006**: El sistema MUST permitir consultar un usuario concreto y listar usuarios, incluyendo su estado (activo o desactivado) y sus roles.
- **FR-007**: El sistema MUST permitir editar los datos de un usuario, incluido su estado (activo o desactivado), excepto su contraseña, que solo cambia mediante FR-021 o el restablecimiento descrito en FR-008.
- **FR-008**: El sistema MUST permitir a quien administra usuarios establecer una nueva contraseña temporal para otro usuario, y MUST exigir a ese usuario cambiarla en su siguiente inicio de sesión.
- **FR-009**: El sistema MUST permitir desactivar usuarios sin eliminar su registro, MUST permitir reactivarlos y MUST NOT ofrecer eliminación física de usuarios.
- **FR-010**: El sistema MUST invalidar de inmediato las sesiones abiertas de un usuario cuando este sea desactivado.

**Administración de roles (RF4)**

- **FR-011**: El sistema MUST permitir dar de alta roles con nombre único y el conjunto de opciones del menú que permiten.
- **FR-012**: El sistema MUST permitir consultar un rol concreto y listar roles, incluyendo sus opciones permitidas.
- **FR-013**: El sistema MUST permitir editar el nombre y las opciones permitidas de un rol, y los cambios MUST aplicar a todos los usuarios que lo tengan.
- **FR-014**: El sistema MUST validar que las opciones asignadas a un rol pertenezcan al catálogo de opciones del menú.
- **FR-015**: El sistema MUST permitir consultar el catálogo de opciones del menú.

**Asignación de roles (RF5)**

- **FR-016**: El sistema MUST permitir asignar a un usuario uno o varios roles, y retirárselos.
- **FR-017**: Los permisos efectivos de un usuario MUST ser la unión de las opciones permitidas por todos sus roles; un usuario sin roles MUST NOT tener ningún permiso.

**Menú del usuario (RF6)**

- **FR-018**: El sistema MUST devolver al usuario en sesión únicamente las opciones del menú que tiene permitidas, sin repeticiones.

**Autorización (RF7)**

- **FR-019**: Cada operación de la API, salvo el inicio de sesión, MUST exigir una sesión válida. Además, toda operación que pertenezca a una opción del menú MUST exigir permiso sobre esa opción; el cierre de sesión y el cambio de contraseña propia solo exigen la sesión válida (también cuando el cambio de contraseña está pendiente), y la consulta del propio menú exige además que no haya un cambio de contraseña pendiente. Las operaciones que no cumplan estas condiciones MUST rechazarse.
- **FR-020**: Las operaciones de administración de usuarios y de asignación de roles MUST requerir permiso sobre `Seguridad.Usuarios`; las de administración de roles y la consulta del catálogo de opciones MUST requerir permiso sobre `Seguridad.Roles`. Cualquier operación futura de negocio MUST requerir permiso sobre `Catalogos`, `Operaciones` o `Reportes` según corresponda.

**Cambio de contraseña (RF8)**

- **FR-021**: El sistema MUST permitir al usuario en sesión cambiar su propia contraseña, exigiendo la contraseña actual y una nueva que cumpla la política.
- **FR-022**: Tras un cambio de contraseña exitoso, el sistema MUST invalidar las demás sesiones abiertas del usuario.

**Datos iniciales**

- **FR-023**: El sistema MUST contar desde su primera puesta en marcha con un usuario administrador con permiso sobre todas las opciones del catálogo, y con el catálogo de opciones: `Catalogos`, `Operaciones`, `Reportes`, `Seguridad.Usuarios` y `Seguridad.Roles`.
- **FR-024**: La contraseña inicial del administrador MUST NOT estar fija en el código ni en la documentación; MUST proporcionarse al desplegar, y el administrador MUST cambiarla en su primer inicio de sesión (US5, escenario 4).

**Seguridad (RNF1)**

- **FR-025**: Las contraseñas MUST almacenarse de forma que no puedan recuperarse en claro, y MUST NOT aparecer en respuestas, registros ni mensajes de error.
- **FR-026**: El sistema MUST aplicar una política de contraseñas: longitud mínima, combinación de tipos de caracteres, y rechazo de contraseñas triviales o iguales al nombre de usuario.
- **FR-027**: El sistema MUST bloquear temporalmente una cuenta tras un número limitado de intentos fallidos consecutivos, ya sea de inicio de sesión o de confirmación de la contraseña actual al cambiarla, y MUST reiniciar el conteo tras un inicio de sesión o un cambio de contraseña exitosos. Mientras la cuenta está bloqueada, el cambio de contraseña se rechaza con el mismo resultado que una contraseña actual incorrecta.
- **FR-028**: El sistema MUST registrar los eventos de seguridad enumerados en US6 escenario 2, con fecha y hora, usuario que actúa, acción y resultado, y los registros MUST NOT contener contraseñas ni credenciales de sesión.
- **FR-029**: El sistema MUST validar todos los datos de entrada y MUST devolver errores sin detalles internos (trazas, estructura de datos, nombres de componentes).
- **FR-030**: Las comunicaciones con la API MUST realizarse de forma cifrada, y la API MUST aceptar peticiones únicamente de los orígenes del front configurados como autorizados.
- **FR-031**: El sistema MUST impedir que se quede sin administración: no se puede desactivar al último usuario con acceso a `Seguridad.Usuarios` y `Seguridad.Roles`, ni quitarle ese acceso mediante edición de roles o de asignaciones.
- **FR-032**: Un usuario MUST NOT poder desactivarse a sí mismo.

### Key Entities

- **Usuario**: persona con acceso al sistema. Atributos: nombre de usuario único, nombre completo, estado (activo/desactivado), contraseña protegida, indicador de cambio de contraseña pendiente, estado de bloqueo temporal. Se relaciona con cero o más Roles.
- **Rol**: conjunto nombrado de permisos. Atributos: nombre único y opciones del menú que permite. Se relaciona con cero o más Usuarios y con una o más Opciones de menú.
- **Opción de menú**: elemento del catálogo fijo (`Catalogos`, `Operaciones`, `Reportes`, `Seguridad.Usuarios`, `Seguridad.Roles`) al que se asocia cada operación de la API y que se concede mediante roles.
- **Sesión**: periodo en que un usuario está identificado. Atributos: usuario, momento de inicio, vigencia, última actividad, estado (abierta/cerrada/vencida).
- **Evento de seguridad**: registro auditable de una acción relevante. Atributos: fecha y hora, usuario que actúa, acción, resultado.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de las operaciones protegidas rechaza las peticiones sin sesión válida y las de usuarios sin permiso sobre la opción correspondiente, verificado por una prueba por cada operación.
- **SC-002**: El menú que recibe cada usuario coincide al 100 % con la unión de las opciones de sus roles, verificado con combinaciones de cero, uno y varios roles.
- **SC-003**: Un usuario autorizado completa el inicio de sesión y obtiene su menú en menos de 2 segundos en condiciones normales de uso.
- **SC-004**: Tras cerrar sesión, desactivar al usuario o cambiar su contraseña, una credencial anterior es rechazada en el 100 % de los intentos.
- **SC-005**: Un cambio de permisos en un rol se refleja en el menú de los usuarios afectados en su siguiente consulta, sin que deban volver a iniciar sesión.
- **SC-006**: Tras el límite de intentos fallidos consecutivos, el 100 % de los intentos posteriores se rechaza durante el tiempo de bloqueo, incluso con la contraseña correcta.
- **SC-007**: Ninguna respuesta, mensaje de error ni registro contiene contraseñas, credenciales de sesión ni información que permita distinguir si un usuario existe o si su cuenta está bloqueada.
- **SC-008**: El 100 % de los eventos de seguridad enumerados queda registrado con fecha y hora, actor, acción y resultado.
- **SC-009**: Es imposible dejar el sistema sin ningún usuario activo con acceso a las opciones de seguridad mediante cualquier combinación de operaciones del módulo.
- **SC-010**: Un administrador nuevo completa el alta de un usuario con sus roles en menos de 3 minutos sin necesidad de apoyo adicional.

## Assumptions

- Los usuarios son personal interno del sistema financiero; no hay autoregistro, recuperación de contraseña por correo, autenticación multifactor ni inicio de sesión único, y quedan fuera de alcance.
- Solo se construye la API (backend); el front (Angular) queda fuera de alcance, pero la API debe poder consumirse desde él.
- El catálogo de opciones del menú es fijo y no se administra desde la API; solo se consulta.
- Las opciones `Catalogos`, `Operaciones` y `Reportes` existen en el catálogo y se pueden conceder, pero sus operaciones de negocio no forman parte de este módulo.
- La asignación de roles a usuarios se considera parte de la administración de usuarios y requiere permiso sobre `Seguridad.Usuarios`; la consulta del catálogo de opciones se considera parte de la administración de roles y requiere permiso sobre `Seguridad.Roles`.
- La desactivación de un usuario es reversible: al reactivarlo conserva sus roles y su contraseña vigente, y la reactivación requiere el mismo permiso que la desactivación (`Seguridad.Usuarios`).
- Durante un bloqueo temporal, el rechazo es indistinguible de cualquier otro inicio de sesión fallido; el desbloqueo es automático al terminar el tiempo de bloqueo y no existe una operación manual de desbloqueo. El bloqueo queda en los registros de seguridad, donde sí es visible para auditoría.
- Los intentos fallidos al confirmar la contraseña actual en un cambio de contraseña comparten el contador y el bloqueo temporal del inicio de sesión, para impedir que una sesión robada sirva para adivinar la contraseña. Decisión tomada por buenas prácticas. El bloqueo no cierra las sesiones ya abiertas y, mientras dura, el cambio de contraseña no se verifica y se rechaza igual que una contraseña actual incorrecta.
- Los roles no se desactivan ni se eliminan (RF4 solo contempla alta, consulta y edición).
- Valores por defecto de la política de seguridad, ajustables por configuración sin cambiar la lógica: contraseña de al menos 12 caracteres con mayúsculas, minúsculas, números y símbolos; bloqueo de 15 minutos tras 5 intentos fallidos consecutivos; sesión que vence tras 30 minutos de inactividad y en todo caso a las 8 horas desde su inicio.
- El cierre de sesión y el cambio de contraseña propia solo requieren sesión válida, también con el cambio de contraseña pendiente; la consulta del propio menú requiere además que no haya un cambio pendiente. Ninguna de las tres pertenece a una opción del menú porque operan sobre el propio usuario. Decisión tomada por buenas prácticas, coherente con US5, escenario 4.
- Los registros de eventos de seguridad se conservan al menos 12 meses; su consulta y explotación quedan fuera de este módulo.
- Los nombres del dominio se expresan en español, conforme a la constitución del proyecto.
