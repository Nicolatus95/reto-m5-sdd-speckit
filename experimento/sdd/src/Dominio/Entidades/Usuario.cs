using Dominio.Reglas;

namespace Dominio.Entidades;

public class Usuario
{
    public const int LongitudMaximaNombreCompleto = 150;

    private Usuario()
    {
    }

    public Guid Id { get; private set; }

    public string NombreUsuario { get; private set; } = string.Empty;

    public string NombreUsuarioNormalizado { get; private set; } = string.Empty;

    public string NombreCompleto { get; private set; } = string.Empty;

    public string HashContrasena { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public bool DebeCambiarContrasena { get; private set; }

    public int IntentosFallidos { get; private set; }

    public DateTime? BloqueadoHastaUtc { get; private set; }

    public DateTime ContrasenaCambiadaUtc { get; private set; }

    public DateTime CreadoUtc { get; private set; }

    public int Version { get; private set; }

    public List<Rol> Roles { get; private set; } = [];

    public List<ContrasenaHistorica> HistorialContrasenas { get; private set; } = [];

    public static Usuario Crear(
        string nombreUsuario,
        string nombreCompleto,
        string hashContrasena,
        bool debeCambiarContrasena,
        DateTime ahoraUtc)
    {
        if (!ReglaNombreUsuario.EsValido(nombreUsuario))
        {
            throw new ArgumentException("El nombre de usuario no cumple el formato permitido.", nameof(nombreUsuario));
        }

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            NombreUsuario = nombreUsuario,
            NombreUsuarioNormalizado = ReglaNombreUsuario.Normalizar(nombreUsuario),
            HashContrasena = hashContrasena,
            Activo = true,
            DebeCambiarContrasena = debeCambiarContrasena,
            ContrasenaCambiadaUtc = ahoraUtc,
            CreadoUtc = ahoraUtc,
        };
        usuario.EditarNombreCompleto(nombreCompleto);
        return usuario;
    }

    public void EditarNombreCompleto(string nombreCompleto)
    {
        var limpio = (nombreCompleto ?? string.Empty).Trim();
        if (limpio.Length is 0 or > LongitudMaximaNombreCompleto)
        {
            throw new ArgumentException(
                $"El nombre completo debe tener entre 1 y {LongitudMaximaNombreCompleto} caracteres.",
                nameof(nombreCompleto));
        }

        NombreCompleto = limpio;
    }

    public bool EstaBloqueado(DateTime ahoraUtc) => BloqueadoHastaUtc is { } hasta && hasta > ahoraUtc;

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public bool RegistrarIntentoFallido(PoliticaBloqueo politica, DateTime ahoraUtc)
    {
        if (EstaBloqueado(ahoraUtc))
        {
            return false;
        }

        if (BloqueadoHastaUtc is not null)
        {
            BloqueadoHastaUtc = null;
            IntentosFallidos = 0;
        }

        IntentosFallidos++;
        if (!politica.DebeBloquear(IntentosFallidos))
        {
            return false;
        }

        BloqueadoHastaUtc = politica.CalcularFin(ahoraUtc);
        return true;
    }

    public void RegistrarInicioExitoso()
    {
        IntentosFallidos = 0;
        BloqueadoHastaUtc = null;
    }

    public void EstablecerContrasena(
        string hashContrasena,
        bool exigirCambio,
        DateTime ahoraUtc,
        PoliticaHistorialContrasena politicaHistorial)
    {
        HistorialContrasenas.Add(ContrasenaHistorica.Crear(Id, HashContrasena, ContrasenaCambiadaUtc));
        foreach (var sobrante in politicaHistorial.SeleccionarSobrantes(HistorialContrasenas))
        {
            HistorialContrasenas.Remove(sobrante);
        }

        HashContrasena = hashContrasena;
        DebeCambiarContrasena = exigirCambio;
        ContrasenaCambiadaUtc = ahoraUtc;
    }

    public void RenovarHash(string hashContrasena) => HashContrasena = hashContrasena;

    public bool ContrasenaCaducada(PoliticaVigenciaContrasena politica, DateTime ahoraUtc) =>
        politica.HaCaducado(ContrasenaCambiadaUtc, ahoraUtc);

    public bool TieneCambioPendiente(PoliticaVigenciaContrasena politica, DateTime ahoraUtc) =>
        DebeCambiarContrasena || ContrasenaCaducada(politica, ahoraUtc);

    public void AsignarRoles(IEnumerable<Rol> roles)
    {
        var nuevos = roles.DistinctBy(r => r.Id).ToList();
        Roles.RemoveAll(actual => nuevos.All(r => r.Id != actual.Id));
        foreach (var rol in nuevos.Where(r => Roles.All(actual => actual.Id != r.Id)))
        {
            Roles.Add(rol);
        }
    }

    public void ActualizarVersion() => Version++;
}
