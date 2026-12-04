namespace Api.Contratos.Roles;

public sealed record SolicitudRol(string? Nombre, string[]? Opciones);

public sealed record Rol(Guid Id, string Nombre, IReadOnlyList<string> Opciones);

public sealed record PaginaRoles(IReadOnlyList<Rol> Elementos, int Pagina, int Tamano, int Total);
