using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Entidades;

public sealed class Usuario
{
    public const int LongitudMaximaNombreCompleto = 150;

    private readonly List<Rol> _roles = [];

    private Usuario()
    {
        NombreUsuario = string.Empty;
        NombreCompleto = string.Empty;
        HashContrasena = string.Empty;
    }

    public Guid Id { get; private set; }
    public string NombreUsuario { get; private set; }
    public string NombreCompleto { get; private set; }
    public string HashContrasena { get; private set; }
    public bool Activo { get; private set; }
    public bool RequiereCambioContrasena { get; private set; }
    public int IntentosFallidos { get; private set; }
    public DateTimeOffset? BloqueadoHasta { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? UltimoAcceso { get; private set; }
    public IReadOnlyCollection<Rol> Roles => _roles;

    public static Usuario Crear(
        string nombreUsuario,
        string nombreCompleto,
        string hashContrasena,
        DateTimeOffset ahora,
        bool requiereCambioContrasena = true)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            NombreUsuario = ReglasDeNombreUsuario.Normalizar(nombreUsuario),
            HashContrasena = hashContrasena,
            Activo = true,
            RequiereCambioContrasena = requiereCambioContrasena,
            FechaCreacion = ahora
        };
        usuario.EditarNombreCompleto(nombreCompleto);
        return usuario;
    }

    public void EditarNombreCompleto(string nombreCompleto)
    {
        var limpio = nombreCompleto?.Trim() ?? string.Empty;
        if (limpio.Length is 0 or > LongitudMaximaNombreCompleto)
        {
            throw new ExcepcionDeValidacion(
                $"El nombre completo es obligatorio y admite hasta {LongitudMaximaNombreCompleto} caracteres.");
        }

        NombreCompleto = limpio;
    }

    public void Desactivar() => Activo = false;

    public void Activar()
    {
        Activo = true;
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }

    public void AsignarRoles(IEnumerable<Rol> roles)
    {
        var nuevos = roles.DistinctBy(r => r.Id).ToList();
        _roles.Clear();
        _roles.AddRange(nuevos);
    }

    public bool EstaBloqueado(DateTimeOffset ahora) => BloqueadoHasta is { } hasta && hasta > ahora;

    public void RegistrarIntentoFallido(DateTimeOffset ahora)
    {
        if (BloqueadoHasta is { } hasta && hasta <= ahora)
        {
            IntentosFallidos = 0;
            BloqueadoHasta = null;
        }

        IntentosFallidos++;
        if (IntentosFallidos >= PoliticaDeBloqueo.IntentosMaximos)
        {
            BloqueadoHasta = ahora + PoliticaDeBloqueo.Duracion;
            IntentosFallidos = 0;
        }
    }

    public void RegistrarAccesoExitoso(DateTimeOffset ahora)
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        UltimoAcceso = ahora;
    }

    public void CambiarContrasena(string nuevoHash)
    {
        HashContrasena = nuevoHash;
        RequiereCambioContrasena = false;
    }

    public void ActualizarHashContrasena(string nuevoHash) => HashContrasena = nuevoHash;

    public IReadOnlySet<OpcionMenu> OpcionesAsignadas() => _roles.SelectMany(r => r.Opciones).ToHashSet();

    public IReadOnlySet<OpcionMenu> OpcionesPermitidas() =>
        Activo && !RequiereCambioContrasena ? OpcionesAsignadas() : new HashSet<OpcionMenu>();
}
