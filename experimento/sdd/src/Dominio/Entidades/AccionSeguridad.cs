namespace Dominio.Entidades;

public enum AccionSeguridad
{
    InicioSesion,
    Bloqueo,
    CierreSesion,
    CambioContrasena,
    RestablecimientoContrasena,
    AltaUsuario,
    EdicionUsuario,
    DesactivacionUsuario,
    ReactivacionUsuario,
    AsignacionRoles,
    AltaRol,
    EdicionRol,
    RechazoPorPermiso,
    CaducidadContrasena,
}
