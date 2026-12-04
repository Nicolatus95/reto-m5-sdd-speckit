using Dominio.Entidades;

namespace Aplicacion.Abstracciones;

public interface IRepositorioSesiones
{
    Task AgregarAsync(Sesion sesion);

    Task<Sesion?> ObtenerPorIdAsync(Guid id);

    Task<Sesion?> ObtenerPorHashAsync(string hashToken);

    Task CerrarTodasDeUsuarioAsync(Guid usuarioId, MotivoCierreSesion motivo, DateTime ahoraUtc, Guid? exceptoSesionId = null);
}
