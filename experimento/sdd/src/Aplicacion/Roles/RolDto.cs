using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Roles;

public sealed record RolDto(Guid Id, string Nombre, IReadOnlyList<string> Opciones)
{
    public static RolDto Desde(Rol rol) =>
        new(rol.Id, rol.Nombre, OpcionesMenu.Todas.Where(rol.Opciones.Contains).ToList());
}

public sealed record SolicitudRolComando(string? Nombre, IReadOnlyList<string>? Opciones);

internal static class ValidadorRol
{
    public static Dictionary<string, string[]> Validar(SolicitudRolComando comando)
    {
        var errores = new Dictionary<string, string[]>();
        var nombre = comando.Nombre?.Trim();
        if (string.IsNullOrEmpty(nombre))
        {
            errores["nombre"] = ["El nombre del rol es obligatorio."];
        }
        else if (nombre.Length > Rol.LongitudMaximaNombre)
        {
            errores["nombre"] = [$"El nombre del rol no puede superar {Rol.LongitudMaximaNombre} caracteres."];
        }

        if (comando.Opciones is not { Count: > 0 })
        {
            errores["opciones"] = ["Debe indicar al menos una opción del menú."];
        }
        else
        {
            var invalidas = comando.Opciones.Where(o => !OpcionesMenu.EsDelCatalogo(o)).Distinct().ToList();
            if (invalidas.Count > 0)
            {
                errores["opciones"] = [$"Opciones fuera del catálogo: {string.Join(", ", invalidas)}."];
            }
        }

        return errores;
    }
}
