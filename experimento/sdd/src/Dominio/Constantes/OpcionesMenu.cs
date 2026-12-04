namespace Dominio.Constantes;

public static class OpcionesMenu
{
    public const string Catalogos = "Catalogos";
    public const string Operaciones = "Operaciones";
    public const string Reportes = "Reportes";
    public const string SeguridadUsuarios = "Seguridad.Usuarios";
    public const string SeguridadRoles = "Seguridad.Roles";

    public static IReadOnlyList<string> Todas { get; } =
        [Catalogos, Operaciones, Reportes, SeguridadUsuarios, SeguridadRoles];

    public static IReadOnlyDictionary<string, string> Nombres { get; } = new Dictionary<string, string>
    {
        [Catalogos] = "Catálogos",
        [Operaciones] = "Operaciones",
        [Reportes] = "Reportes",
        [SeguridadUsuarios] = "Seguridad: usuarios",
        [SeguridadRoles] = "Seguridad: roles",
    };

    public static bool EsDelCatalogo(string? codigo) =>
        codigo is not null && Todas.Contains(codigo);
}
