namespace Api.Contratos.Usuarios;

public sealed record RolResumen(Guid Id, string Nombre);

public sealed record Usuario(
    Guid Id,
    string NombreUsuario,
    string NombreCompleto,
    bool Activo,
    bool DebeCambiarContrasena,
    bool Bloqueado,
    IReadOnlyList<RolResumen> Roles);

public sealed record SolicitudAltaUsuario(string? NombreUsuario, string? NombreCompleto, string? ContrasenaInicial, Guid[]? RolesIds);

public sealed record SolicitudEditarUsuario(string? NombreCompleto, bool? Activo);

public sealed record SolicitudAsignarRoles(Guid[]? RolesIds);

public sealed record SolicitudRestablecerContrasena(string? ContrasenaTemporal);

public sealed record PaginaUsuarios(IReadOnlyList<Usuario> Elementos, int Pagina, int Tamano, int Total);
