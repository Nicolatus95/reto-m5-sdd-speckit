namespace Dominio.Entidades;

public class Sesion
{
    private Sesion()
    {
    }

    public Guid Id { get; private set; }

    public Guid UsuarioId { get; private set; }

    public string HashToken { get; private set; } = string.Empty;

    public DateTime InicioUtc { get; private set; }

    public DateTime UltimaActividadUtc { get; private set; }

    public DateTime ExpiraUtc { get; private set; }

    public DateTime? CerradaUtc { get; private set; }

    public MotivoCierreSesion? MotivoCierre { get; private set; }

    public static Sesion Abrir(Guid usuarioId, string hashToken, DateTime inicioUtc, DateTime expiraUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            HashToken = hashToken,
            InicioUtc = inicioUtc,
            UltimaActividadUtc = inicioUtc,
            ExpiraUtc = expiraUtc,
        };

    public void Cerrar(MotivoCierreSesion motivo, DateTime ahoraUtc)
    {
        if (CerradaUtc is not null)
        {
            return;
        }

        CerradaUtc = ahoraUtc;
        MotivoCierre = motivo;
    }

    public void RegistrarActividad(DateTime ahoraUtc) => UltimaActividadUtc = ahoraUtc;
}
