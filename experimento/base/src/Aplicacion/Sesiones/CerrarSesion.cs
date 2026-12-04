using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Sesiones;

public sealed class CerrarSesion(
    IRepositorioSesiones sesiones,
    IRepositorioUsuarios usuarios,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    TimeProvider reloj)
{
    public async Task EjecutarAsync(Actor actor, CancellationToken cancelacion)
    {
        var sesion = await sesiones.ObtenerPorIdAsync(actor.SesionId, cancelacion);
        if (sesion is null || sesion.UsuarioId != actor.UsuarioId)
        {
            return;
        }

        sesion.Revocar(reloj.GetUtcNow());
        var usuario = await usuarios.ObtenerPorIdAsync(actor.UsuarioId, cancelacion);
        auditoria.Registrar(TipoEventoAuditoria.CierreSesion, actor.UsuarioId, usuario?.NombreUsuario, null, actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
    }
}
