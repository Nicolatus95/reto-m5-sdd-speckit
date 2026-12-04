using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Usuarios;

public sealed record ComandoCrearUsuario(
    string NombreUsuario,
    string NombreCompleto,
    string ContrasenaTemporal,
    IReadOnlyCollection<Guid> RolesIds);

public sealed class CrearUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    IHasheadorContrasena hasheador,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor,
    TimeProvider reloj)
{
    public async Task<UsuarioDto> EjecutarAsync(Actor actor, ComandoCrearUsuario comando, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        var nombreUsuario = ReglasDeNombreUsuario.Normalizar(comando.NombreUsuario);
        PoliticaDeContrasena.Validar(comando.ContrasenaTemporal, nombreUsuario);

        if (await usuarios.ExisteNombreUsuarioAsync(nombreUsuario, cancelacion))
        {
            throw new ExcepcionDeConflicto("Ya existe un usuario con ese nombre de usuario.");
        }

        var rolesAsignados = await roles.ObtenerPorIdsAsync(comando.RolesIds, cancelacion);
        AsignacionDeRoles.ValidarExistencia(comando.RolesIds, rolesAsignados);
        ReglasDePrivilegios.ValidarOtorgamiento(servicioDeActor.OpcionesPermitidas(quienActua), rolesAsignados.SelectMany(r => r.Opciones));

        var usuario = Usuario.Crear(
            nombreUsuario,
            comando.NombreCompleto,
            hasheador.Hashear(comando.ContrasenaTemporal),
            reloj.GetUtcNow());
        usuario.AsignarRoles(rolesAsignados);

        usuarios.Agregar(usuario);
        auditoria.Registrar(TipoEventoAuditoria.UsuarioCreado, quienActua.Id, quienActua.NombreUsuario, $"Usuario '{usuario.NombreUsuario}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
        return usuario.ADto();
    }
}

internal static class AsignacionDeRoles
{
    public static void ValidarExistencia(IReadOnlyCollection<Guid> idsSolicitados, IReadOnlyList<Rol> encontrados)
    {
        if (idsSolicitados.Distinct().Count() != encontrados.Count)
        {
            throw new ExcepcionDeValidacion("Uno o más roles indicados no existen.");
        }
    }
}
