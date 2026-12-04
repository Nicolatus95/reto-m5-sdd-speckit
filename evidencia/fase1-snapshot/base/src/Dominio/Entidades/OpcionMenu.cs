namespace Seguridad.Dominio.Entidades;

public enum OpcionMenu
{
    Catalogos,
    Operaciones,
    Reportes,
    SeguridadUsuarios,
    SeguridadRoles
}

public static class OpcionMenuExtensiones
{
    private static readonly IReadOnlyDictionary<OpcionMenu, string> Codigos = new Dictionary<OpcionMenu, string>
    {
        [OpcionMenu.Catalogos] = "Catalogos",
        [OpcionMenu.Operaciones] = "Operaciones",
        [OpcionMenu.Reportes] = "Reportes",
        [OpcionMenu.SeguridadUsuarios] = "Seguridad.Usuarios",
        [OpcionMenu.SeguridadRoles] = "Seguridad.Roles"
    };

    public static IReadOnlyCollection<OpcionMenu> Todas { get; } = Enum.GetValues<OpcionMenu>();

    public static string Codigo(this OpcionMenu opcion) => Codigos[opcion];

    public static bool TryParsearCodigo(string? codigo, out OpcionMenu opcion)
    {
        foreach (var (clave, valor) in Codigos)
        {
            if (string.Equals(valor, codigo, StringComparison.Ordinal))
            {
                opcion = clave;
                return true;
            }
        }

        opcion = default;
        return false;
    }
}
