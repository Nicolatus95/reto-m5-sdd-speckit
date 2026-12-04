using Seguridad.Dominio.Excepciones;

namespace Seguridad.Dominio.Entidades;

public sealed class Rol
{
    public const int LongitudMaximaNombre = 80;
    public const int LongitudMaximaDescripcion = 250;
    public const string NombreAdministrador = "Administrador";

    private HashSet<OpcionMenu> _opciones = [];

    private Rol()
    {
        Nombre = string.Empty;
    }

    public Guid Id { get; private set; }
    public string Nombre { get; private set; }
    public string? Descripcion { get; private set; }
    public bool EsDelSistema { get; private set; }
    public IReadOnlyCollection<OpcionMenu> Opciones => _opciones;

    public static Rol Crear(string nombre, string? descripcion, IEnumerable<OpcionMenu> opciones)
    {
        var rol = new Rol { Id = Guid.NewGuid() };
        rol.AplicarDatos(nombre, descripcion, opciones);
        return rol;
    }

    public static Rol CrearAdministrador() =>
        new()
        {
            Id = Guid.NewGuid(),
            Nombre = NombreAdministrador,
            Descripcion = "Acceso total al sistema.",
            EsDelSistema = true,
            _opciones = [.. OpcionMenuExtensiones.Todas]
        };

    public void Editar(string nombre, string? descripcion, IEnumerable<OpcionMenu> opciones)
    {
        if (EsDelSistema)
        {
            throw new ExcepcionOperacionNoPermitida("Los roles del sistema no se pueden modificar.");
        }

        AplicarDatos(nombre, descripcion, opciones);
    }

    public void SincronizarOpcionesDelAdministrador()
    {
        if (EsDelSistema)
        {
            _opciones = [.. OpcionMenuExtensiones.Todas];
        }
    }

    private void AplicarDatos(string nombre, string? descripcion, IEnumerable<OpcionMenu> opciones)
    {
        var nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (nombreLimpio.Length is 0 or > LongitudMaximaNombre)
        {
            throw new ExcepcionDeValidacion($"El nombre del rol es obligatorio y admite hasta {LongitudMaximaNombre} caracteres.");
        }

        var descripcionLimpia = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        if (descripcionLimpia?.Length > LongitudMaximaDescripcion)
        {
            throw new ExcepcionDeValidacion($"La descripción admite hasta {LongitudMaximaDescripcion} caracteres.");
        }

        var opcionesUnicas = opciones.ToHashSet();
        if (opcionesUnicas.Any(o => !Enum.IsDefined(o)))
        {
            throw new ExcepcionDeValidacion("El rol incluye opciones de menú inexistentes.");
        }

        Nombre = nombreLimpio;
        Descripcion = descripcionLimpia;
        _opciones = opcionesUnicas;
    }
}
