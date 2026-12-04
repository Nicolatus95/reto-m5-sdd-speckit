using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Comun;

public sealed record RolResumenDto(Guid Id, string Nombre);

public sealed record RolDto(Guid Id, string Nombre, string? Descripcion, bool EsDelSistema, IReadOnlyList<string> Opciones);

public sealed record UsuarioDto(
    Guid Id,
    string NombreUsuario,
    string NombreCompleto,
    bool Activo,
    bool RequiereCambioContrasena,
    DateTimeOffset FechaCreacion,
    DateTimeOffset? UltimoAcceso,
    IReadOnlyList<RolResumenDto> Roles);

public sealed record ResultadoPaginado<T>(IReadOnlyList<T> Elementos, int Pagina, int TamanoPagina, int Total);

internal static class Mapeos
{
    public static UsuarioDto ADto(this Usuario usuario) =>
        new(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.Activo,
            usuario.RequiereCambioContrasena,
            usuario.FechaCreacion,
            usuario.UltimoAcceso,
            [.. usuario.Roles.OrderBy(r => r.Nombre).Select(r => new RolResumenDto(r.Id, r.Nombre))]);

    public static RolDto ADto(this Rol rol) =>
        new(rol.Id, rol.Nombre, rol.Descripcion, rol.EsDelSistema, [.. rol.Opciones.Order().Select(o => o.Codigo())]);
}
