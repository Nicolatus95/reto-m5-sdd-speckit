using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Usuarios;

public sealed class AsignarRolesAUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor)
{
    public async Task<UsuarioDto> EjecutarAsync(
        Actor actor,
        Guid usuarioId,
        IReadOnlyCollection<Guid> rolesIds,
        CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        if (quienActua.Id == usuarioId)
        {
            throw new ExcepcionOperacionNoPermitida("Un usuario no puede modificar sus propios roles.");
        }

        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");
        var opcionesDelActor = servicioDeActor.OpcionesPermitidas(quienActua);
        ReglasDePrivilegios.ValidarGestion(opcionesDelActor, usuario.OpcionesAsignadas());

        var nuevosRoles = await roles.ObtenerPorIdsAsync(rolesIds, cancelacion);
        AsignacionDeRoles.ValidarExistencia(rolesIds, nuevosRoles);
        ReglasDePrivilegios.ValidarOtorgamiento(opcionesDelActor, nuevosRoles.SelectMany(r => r.Opciones));

        usuario.AsignarRoles(nuevosRoles);

        auditoria.Registrar(
            TipoEventoAuditoria.RolesAsignados,
            quienActua.Id,
            quienActua.NombreUsuario,
            $"Usuario '{usuario.NombreUsuario}': {string.Join(", ", nuevosRoles.Select(r => r.Nombre).Order())}.",
            actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
        return usuario.ADto();
    }
}
