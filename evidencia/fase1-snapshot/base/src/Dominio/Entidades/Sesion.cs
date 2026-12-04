namespace Seguridad.Dominio.Entidades;

public sealed class Sesion
{
    private Sesion()
    {
    }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public DateTimeOffset EmitidaEn { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }
    public DateTimeOffset? RevocadaEn { get; private set; }

    public static Sesion Iniciar(Guid usuarioId, DateTimeOffset ahora, TimeSpan vigencia) =>
        new()
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmitidaEn = ahora,
            ExpiraEn = ahora + vigencia
        };

    public bool EstaVigente(DateTimeOffset ahora) => RevocadaEn is null && ExpiraEn > ahora;

    public void Revocar(DateTimeOffset ahora) => RevocadaEn ??= ahora;
}
