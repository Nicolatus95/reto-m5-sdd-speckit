namespace Seguridad.Dominio.Entidades;

public enum TipoEventoAuditoria
{
    InicioSesionExitoso,
    InicioSesionFallido,
    CierreSesion,
    CambioContrasena,
    CambioContrasenaFallido,
    UsuarioCreado,
    UsuarioEditado,
    UsuarioDesactivado,
    UsuarioActivado,
    RolesAsignados,
    RolCreado,
    RolEditado
}

public sealed class EventoAuditoria
{
    public const int LongitudMaximaDetalle = 500;

    private EventoAuditoria()
    {
    }

    public Guid Id { get; private set; }
    public DateTimeOffset Fecha { get; private set; }
    public TipoEventoAuditoria Tipo { get; private set; }
    public Guid? ActorId { get; private set; }
    public string? NombreUsuarioActor { get; private set; }
    public string? Detalle { get; private set; }
    public string? DireccionIp { get; private set; }

    public static EventoAuditoria Registrar(
        DateTimeOffset fecha,
        TipoEventoAuditoria tipo,
        Guid? actorId,
        string? nombreUsuarioActor,
        string? detalle,
        string? direccionIp)
    {
        return new EventoAuditoria
        {
            Id = Guid.NewGuid(),
            Fecha = fecha,
            Tipo = tipo,
            ActorId = actorId,
            NombreUsuarioActor = Truncar(nombreUsuarioActor, 100),
            Detalle = Truncar(detalle, LongitudMaximaDetalle),
            DireccionIp = Truncar(direccionIp, 45)
        };
    }

    private static string? Truncar(string? valor, int maximo) =>
        valor is { Length: > 0 } && valor.Length > maximo ? valor[..maximo] : valor;
}
