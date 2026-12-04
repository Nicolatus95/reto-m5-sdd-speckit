namespace Seguridad.Dominio.Entidades;

public sealed class ContrasenaAnterior
{
    private ContrasenaAnterior()
    {
        Hash = string.Empty;
    }

    public Guid Id { get; private set; }
    public string Hash { get; private set; }
    public DateTimeOffset ReemplazadaEn { get; private set; }

    internal static ContrasenaAnterior Registrar(string hash, DateTimeOffset reemplazadaEn) =>
        new() { Id = Guid.NewGuid(), Hash = hash, ReemplazadaEn = reemplazadaEn };
}
