using Dominio.Reglas;

namespace Dominio.Entidades;

public class EventoSeguridad
{
    public const int LongitudMaximaDetalle = 200;

    private EventoSeguridad()
    {
    }

    public Guid Id { get; private set; }

    public DateTime FechaUtc { get; private set; }

    public Guid? ActorUsuarioId { get; private set; }

    public string ActorNombreUsuario { get; private set; } = string.Empty;

    public AccionSeguridad Accion { get; private set; }

    public ResultadoSeguridad Resultado { get; private set; }

    public Guid? ObjetivoId { get; private set; }

    public string? Detalle { get; private set; }

    public static EventoSeguridad Crear(
        DateTime fechaUtc,
        Guid? actorUsuarioId,
        string? actorNombreUsuario,
        AccionSeguridad accion,
        ResultadoSeguridad resultado,
        Guid? objetivoId,
        string? detalle)
    {
        var detalleAcotado = detalle is { Length: > LongitudMaximaDetalle }
            ? detalle[..LongitudMaximaDetalle]
            : detalle;

        return new EventoSeguridad
        {
            Id = Guid.NewGuid(),
            FechaUtc = fechaUtc,
            ActorUsuarioId = actorUsuarioId,
            ActorNombreUsuario = ReglaNombreUsuario.EsValido(actorNombreUsuario)
                ? actorNombreUsuario!
                : ReglaNombreUsuario.MarcadorInvalido,
            Accion = accion,
            Resultado = resultado,
            ObjetivoId = objetivoId,
            Detalle = detalleAcotado,
        };
    }
}
