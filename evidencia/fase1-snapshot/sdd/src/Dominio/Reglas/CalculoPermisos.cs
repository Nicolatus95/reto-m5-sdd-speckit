using Dominio.Entidades;

namespace Dominio.Reglas;

public static class CalculoPermisos
{
    public static IReadOnlyCollection<string> Calcular(IEnumerable<Rol> roles) =>
        roles.SelectMany(r => r.Opciones).Distinct().ToList();
}
