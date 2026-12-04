using Seguridad.Aplicacion.Roles;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Aplicacion.Pruebas;

public class RolesPruebas
{
    private readonly Entorno _entorno = new();

    private CrearRol Crear() => new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor);

    private EditarRol Editar() => new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor);

    [Fact]
    public async Task Crea_un_rol_con_sus_opciones()
    {
        var dto = await Crear().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador),
            new("Auditor", "Solo lectura", ["Reportes", "Catalogos", "Reportes"]),
            CancellationToken.None);

        Assert.Equal(["Catalogos", "Reportes"], dto.Opciones);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.RolCreado);
    }

    [Fact]
    public async Task Rechaza_opciones_que_no_estan_en_el_catalogo()
    {
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => Crear().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador), new("X", null, ["Inexistente"]), CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => Crear().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador), new("X", null, ["reportes"]), CancellationToken.None));
    }

    [Fact]
    public async Task Rechaza_nombres_duplicados_sin_distinguir_mayusculas()
    {
        await Assert.ThrowsAsync<ExcepcionDeConflicto>(() => Crear().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador), new("REPORTES", null, []), CancellationToken.None));
    }

    [Fact]
    public async Task Edita_un_rol_y_permite_conservar_su_propio_nombre()
    {
        var dto = await Editar().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador),
            _entorno.RolReportes.Id,
            new("Reportes", "Nueva descripción", ["Reportes", "Operaciones"]),
            CancellationToken.None);

        Assert.Equal(["Operaciones", "Reportes"], dto.Opciones);
        Assert.Equal("Nueva descripción", dto.Descripcion);
    }

    [Fact]
    public async Task No_se_puede_renombrar_a_un_nombre_existente()
    {
        var otro = Rol.Crear("Otro", null, []);
        _entorno.Repos.Roles.Add(otro);

        await Assert.ThrowsAsync<ExcepcionDeConflicto>(() => Editar().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador), otro.Id, new("reportes", null, []), CancellationToken.None));
    }

    [Fact]
    public async Task El_rol_administrador_no_se_puede_editar()
    {
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(() => Editar().EjecutarAsync(
            _entorno.ActorDe(_entorno.Administrador),
            _entorno.Administrador.Roles.Single().Id,
            new("Administrador", null, []),
            CancellationToken.None));
    }

    [Fact]
    public async Task Un_gestor_de_roles_no_puede_otorgar_ni_quitar_opciones_que_no_tiene()
    {
        var rolGestor = Rol.Crear("GestorRoles", null, [OpcionMenu.SeguridadRoles]);
        _entorno.Repos.Roles.Add(rolGestor);
        var gestor = _entorno.AgregarUsuario("gestor", Entorno.ContrasenaValida, [rolGestor]);
        var actor = _entorno.ActorDe(gestor);

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(() => Crear().EjecutarAsync(
            actor, new("Escalado", null, ["Seguridad.Usuarios"]), CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(() => Editar().EjecutarAsync(
            actor, _entorno.RolReportes.Id, new("Reportes", null, []), CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(() => Editar().EjecutarAsync(
            actor, rolGestor.Id, new("GestorRoles", null, ["Seguridad.Roles", "Seguridad.Usuarios"]), CancellationToken.None));
    }

    [Fact]
    public async Task Consulta_roles_por_id_y_en_lista()
    {
        var dto = await new ObtenerRol(_entorno.Repos).EjecutarAsync(_entorno.RolReportes.Id, CancellationToken.None);
        var lista = await new ListarRoles(_entorno.Repos).EjecutarAsync(CancellationToken.None);

        Assert.Equal("Reportes", dto.Nombre);
        Assert.Equal(2, lista.Count);
        await Assert.ThrowsAsync<ExcepcionNoEncontrado>(
            () => new ObtenerRol(_entorno.Repos).EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public void El_catalogo_de_opciones_expone_los_codigos_de_los_requisitos()
    {
        Assert.Equal(
            ["Catalogos", "Operaciones", "Reportes", "Seguridad.Roles", "Seguridad.Usuarios"],
            new ListarOpcionesDeMenu().Ejecutar().Order());
    }
}
