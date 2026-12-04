# Requisitos · Módulo de seguridad (caso principal)

Insumo común para las dos corridas (línea base y SDD). No se modifica durante la corrida.

## Contexto
Sistema financiero interno. Este módulo controla quién entra al sistema y a qué opciones del menú tiene acceso.
Se construye solo la API REST (backend); el front (Angular) queda fuera de alcance, pero la API debe poder
consumirse desde él.

## Requisitos funcionales
- **RF1 · Inicio de sesión:** un usuario inicia sesión con nombre de usuario y contraseña. La respuesta debe
  permitir al front identificar al usuario en las peticiones siguientes.
- **RF2 · Cierre de sesión:** el usuario puede cerrar su sesión.
- **RF3 · Administración de usuarios:** alta, consulta, edición y desactivación de usuarios.
- **RF4 · Administración de roles:** alta, consulta y edición de roles. Cada rol define qué opciones del menú
  permite.
- **RF5 · Asignación de roles:** un usuario puede tener uno o varios roles; sus permisos son la unión de los
  permisos de sus roles.
- **RF6 · Menú del usuario:** la API devuelve las opciones del menú que el usuario en sesión tiene permitidas.
- **RF7 · Autorización:** cada operación de la API corresponde a una opción del menú y solo la puede ejecutar
  un usuario con permiso sobre esa opción. RF3, RF4 y RF5 corresponden a las opciones de seguridad.
- **RF8 · Cambio de contraseña:** el usuario en sesión puede cambiar su propia contraseña.

## Datos iniciales
- Un usuario administrador inicial con todos los permisos.
- Catálogo de opciones del menú: `Catalogos`, `Operaciones`, `Reportes`, `Seguridad.Usuarios`,
  `Seguridad.Roles`.

## Requisitos no funcionales
- **RNF1:** el módulo debe ser seguro según las buenas prácticas de la industria para un sistema financiero.
- **RNF2:** stack y arquitectura según las convenciones del proyecto.
