namespace Dominio.Entidades;

public class ContrasenaHistorica
{
    private ContrasenaHistorica()
    {
    }

    public Guid Id { get; private set; }

    public Guid UsuarioId { get; private set; }

    public string HashContrasena { get; private set; } = string.Empty;

    public DateTime EstablecidaUtc { get; private set; }

    public static ContrasenaHistorica Crear(Guid usuarioId, string hashContrasena, DateTime establecidaUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            HashContrasena = hashContrasena,
            EstablecidaUtc = establecidaUtc,
        };
}
