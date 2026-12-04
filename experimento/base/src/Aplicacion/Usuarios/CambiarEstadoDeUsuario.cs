using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Usuarios;

public sealed class DesactivarUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor,
    TimeProvider reloj)
{
    public async Task EjecutarAsync(Actor actor, Guid id, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        if (quienActua.Id == id)
        {
            throw new ExcepcionOperacionNoPermitida("Un usuario no puede desactivarse a sí mismo.");
        }

        var usuario = await usuarios.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");
        ReglasDePrivilegios.ValidarGestion(servicioDeActor.OpcionesPermitidas(quienActua), usuario.OpcionesAsignadas());

        var ahora = reloj.GetUtcNow();
        usuario.Desactivar();
        foreach (var sesion in await sesiones.ObtenerVigentesDeUsuarioAsync(id, ahora, cancelacion))
        {
            sesion.Revocar(ahora);
        }

        auditoria.Registrar(TipoEventoAuditoria.UsuarioDesactivado, quienActua.Id, quienActua.NombreUsuario, $"Usuario '{usuario.NombreUsuario}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
    }
}

public sealed class ActivarUsuario(
    IRepositorioUsuarios usuarios,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor)
{
    public async Task EjecutarAsync(Actor actor, Guid id, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        var usuario = await usuarios.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");
        ReglasDePrivilegios.ValidarGestion(servicioDeActor.OpcionesPermitidas(quienActua), usuario.OpcionesAsignadas());

        usuario.Activar();

        auditoria.Registrar(TipoEventoAuditoria.UsuarioActivado, quienActua.Id, quienActua.NombreUsuario, $"Usuario '{usuario.NombreUsuario}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
    }
}
