using Dominio.Entidades;

namespace Aplicacion.Usuarios;

public sealed record RolResumenDto(Guid Id, string Nombre);

/// <summary>Proyección pública de un usuario: no contiene la contraseña ni nada derivado de ella (FR-025).</summary>
public sealed record UsuarioDto(
    Guid Id,
    string NombreUsuario,
    string NombreCompleto,
    bool Activo,
    bool DebeCambiarContrasena,
    bool Bloqueado,
    IReadOnlyList<RolResumenDto> Roles)
{
    public static UsuarioDto Desde(Usuario usuario, DateTime ahoraUtc) =>
        new(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.Activo,
            usuario.DebeCambiarContrasena,
            usuario.EstaBloqueado(ahoraUtc),
            usuario.Roles.OrderBy(r => r.NombreNormalizado).Select(r => new RolResumenDto(r.Id, r.Nombre)).ToList());
}
