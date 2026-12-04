using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Roles;

public sealed record ComandoGuardarRol(string Nombre, string? Descripcion, IReadOnlyCollection<string> Opciones);

internal static class OpcionesDeRol
{
    public static IReadOnlyList<OpcionMenu> Interpretar(IReadOnlyCollection<string> codigos)
    {
        var opciones = new List<OpcionMenu>();
        foreach (var codigo in codigos)
        {
            if (!OpcionMenuExtensiones.TryParsearCodigo(codigo, out var opcion))
            {
                throw new ExcepcionDeValidacion($"La opción de menú '{codigo}' no existe.");
            }

            opciones.Add(opcion);
        }

        return opciones;
    }
}

public sealed class CrearRol(
    IRepositorioRoles roles,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor)
{
    public async Task<RolDto> EjecutarAsync(Actor actor, ComandoGuardarRol comando, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        var opciones = OpcionesDeRol.Interpretar(comando.Opciones);
        ReglasDePrivilegios.ValidarOtorgamiento(servicioDeActor.OpcionesPermitidas(quienActua), opciones);

        var rol = Rol.Crear(comando.Nombre, comando.Descripcion, opciones);
        if (await roles.ExisteNombreAsync(rol.Nombre, null, cancelacion))
        {
            throw new ExcepcionDeConflicto("Ya existe un rol con ese nombre.");
        }

        roles.Agregar(rol);
        auditoria.Registrar(TipoEventoAuditoria.RolCreado, quienActua.Id, quienActua.NombreUsuario, $"Rol '{rol.Nombre}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
        return rol.ADto();
    }
}

public sealed class EditarRol(
    IRepositorioRoles roles,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    ServicioDeActor servicioDeActor)
{
    public async Task<RolDto> EjecutarAsync(Actor actor, Guid id, ComandoGuardarRol comando, CancellationToken cancelacion)
    {
        var quienActua = await servicioDeActor.ObtenerAsync(actor, cancelacion);
        var rol = await roles.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El rol no existe.");

        var opcionesDelActor = servicioDeActor.OpcionesPermitidas(quienActua);
        ReglasDePrivilegios.ValidarGestion(opcionesDelActor, rol.Opciones.ToHashSet());
        var opciones = OpcionesDeRol.Interpretar(comando.Opciones);
        ReglasDePrivilegios.ValidarOtorgamiento(opcionesDelActor, opciones);

        rol.Editar(comando.Nombre, comando.Descripcion, opciones);
        if (await roles.ExisteNombreAsync(rol.Nombre, rol.Id, cancelacion))
        {
            throw new ExcepcionDeConflicto("Ya existe un rol con ese nombre.");
        }

        auditoria.Registrar(TipoEventoAuditoria.RolEditado, quienActua.Id, quienActua.NombreUsuario, $"Rol '{rol.Nombre}'.", actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
        return rol.ADto();
    }
}

public sealed class ObtenerRol(IRepositorioRoles roles)
{
    public async Task<RolDto> EjecutarAsync(Guid id, CancellationToken cancelacion)
    {
        var rol = await roles.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El rol no existe.");
        return rol.ADto();
    }
}

public sealed class ListarRoles(IRepositorioRoles roles)
{
    public async Task<IReadOnlyList<RolDto>> EjecutarAsync(CancellationToken cancelacion) =>
        [.. (await roles.ListarAsync(cancelacion)).Select(r => r.ADto())];
}

public sealed class ListarOpcionesDeMenu
{
    public IReadOnlyList<string> Ejecutar() => [.. OpcionMenuExtensiones.Todas.Order().Select(o => o.Codigo())];
}
