using Seguridad.Aplicacion.Abstracciones;

namespace Seguridad.Aplicacion.Sesiones;

public sealed class ValidarSesion(IRepositorioSesiones sesiones, IRepositorioUsuarios usuarios, TimeProvider reloj)
{
    public async Task<bool> EjecutarAsync(Guid sesionId, Guid usuarioId, CancellationToken cancelacion)
    {
        var sesion = await sesiones.ObtenerPorIdAsync(sesionId, cancelacion);
        if (sesion is null || sesion.UsuarioId != usuarioId || !sesion.EstaVigente(reloj.GetUtcNow()))
        {
            return false;
        }

        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId, cancelacion);
        return usuario is { Activo: true };
    }
}
