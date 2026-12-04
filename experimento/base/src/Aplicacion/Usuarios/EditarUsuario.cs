using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Usuarios;

public sealed record ComandoEditarUsuario(string NombreCompleto);

public sealed class EditarUsuario(
    IRepositorioUsuarios usuarios,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor)
{
    public async Task<UsuarioDto> EjecutarAsync(Actor actor, Guid id, ComandoEditarUsuario comando, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        var usuario = await usuarios.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");
        ReglasDePrivilegios.ValidarGestion(servicioDeActor.OpcionesPermitidas(quienActua), usuario.OpcionesAsignadas());

        usuario.EditarNombreCompleto(comando.NombreCompleto);

        auditoria.Registrar(TipoEventoAuditoria.UsuarioEditado, quienActua.Id, quienActua.NombreUsuario, $"Usuario '{usuario.NombreUsuario}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
        return usuario.ADto();
    }
}
