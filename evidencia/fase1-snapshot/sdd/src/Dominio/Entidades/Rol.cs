using Dominio.Constantes;

namespace Dominio.Entidades;

public class Rol
{
    public const int LongitudMaximaNombre = 100;

    private Rol()
    {
    }

    public Guid Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string NombreNormalizado { get; private set; } = string.Empty;

    public int Version { get; private set; }

    public List<RolOpcion> OpcionesAsignadas { get; private set; } = [];

    public IReadOnlyCollection<string> Opciones => OpcionesAsignadas.Select(o => o.OpcionCodigo).ToList();

    public static Rol Crear(string nombre, IEnumerable<string> opciones)
    {
        var rol = new Rol { Id = Guid.NewGuid() };
        rol.Editar(nombre, opciones);
        return rol;
    }

    public void Editar(string nombre, IEnumerable<string> opciones)
    {
        var limpio = (nombre ?? string.Empty).Trim();
        if (limpio.Length is 0 or > LongitudMaximaNombre)
        {
            throw new ArgumentException($"El nombre del rol debe tener entre 1 y {LongitudMaximaNombre} caracteres.", nameof(nombre));
        }

        var nuevas = opciones.Distinct().ToList();
        if (nuevas.Count == 0 || nuevas.Any(o => !OpcionesMenu.EsDelCatalogo(o)))
        {
            throw new ArgumentException("El rol debe tener al menos una opción y todas deben ser del catálogo.", nameof(opciones));
        }

        Nombre = limpio;
        NombreNormalizado = NormalizarNombre(limpio);
        OpcionesAsignadas.RemoveAll(o => !nuevas.Contains(o.OpcionCodigo));
        foreach (var codigo in nuevas.Where(c => OpcionesAsignadas.All(o => o.OpcionCodigo != c)))
        {
            OpcionesAsignadas.Add(new RolOpcion { RolId = Id, OpcionCodigo = codigo });
        }
    }

    public void ActualizarVersion() => Version++;

    public static string NormalizarNombre(string nombre) => nombre.Trim().ToUpperInvariant();
}
