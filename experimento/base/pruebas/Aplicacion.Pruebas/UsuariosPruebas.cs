using Seguridad.Aplicacion.Comun;
using Seguridad.Aplicacion.Menu;
using Seguridad.Aplicacion.Usuarios;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Pruebas;

public class UsuariosPruebas
{
    private const string Temporal = "Temporal#Clave123";
    private readonly Entorno _entorno = new();

    private CrearUsuario Crear() =>
        new(_entorno.Repos, _entorno.Repos, _entorno.Hasheador, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor, _entorno.Reloj);

    private AsignarRolesAUsuario Asignar() =>
        new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor);

    private DesactivarUsuario Desactivar() =>
        new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor, _entorno.Reloj);

    private ActivarUsuario Activar() => new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor);

    private EditarUsuario Editar() => new(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.ServicioDeActor);

    private Actor Admin() => _entorno.ActorDe(_entorno.Administrador);

    [Fact]
    public async Task Crea_un_usuario_con_contrasena_hasheada_que_debe_cambiarse()
    {
        var dto = await Crear().EjecutarAsync(
            Admin(),
            new("  Lucia ", "Lucía Pérez", Temporal, [_entorno.RolReportes.Id]),
            CancellationToken.None);

        var usuario = _entorno.Repos.Usuarios.Single(u => u.Id == dto.Id);
        Assert.Equal("lucia", dto.NombreUsuario);
        Assert.True(dto.RequiereCambioContrasena);
        Assert.Equal(_entorno.Hasheador.Hashear(Temporal), usuario.HashContrasena);
        Assert.Equal("Reportes", Assert.Single(dto.Roles).Nombre);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.UsuarioCreado);
    }

    [Fact]
    public async Task Rechaza_nombre_de_usuario_duplicado_sin_distinguir_mayusculas()
    {
        await Assert.ThrowsAsync<ExcepcionDeConflicto>(() => Crear().EjecutarAsync(
            Admin(), new("ADMIN", "Otro", Temporal, []), CancellationToken.None));
    }

    [Fact]
    public async Task Rechaza_contrasena_temporal_que_incumple_la_politica()
    {
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => Crear().EjecutarAsync(
            Admin(), new("lucia", "Lucía", "corta", []), CancellationToken.None));
    }

    [Fact]
    public async Task Rechaza_roles_inexistentes()
    {
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => Crear().EjecutarAsync(
            Admin(), new("lucia", "Lucía", Temporal, [Guid.NewGuid()]), CancellationToken.None));
    }

    [Fact]
    public async Task Un_gestor_de_usuarios_no_puede_otorgar_permisos_que_no_tiene()
    {
        var gestor = GestorDeUsuarios();

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(() => Crear().EjecutarAsync(
            _entorno.ActorDe(gestor), new("lucia", "Lucía", Temporal, [_entorno.Administrador.Roles.Single().Id]), CancellationToken.None));
    }

    [Fact]
    public async Task Un_gestor_de_usuarios_puede_otorgar_un_rol_dentro_de_sus_permisos()
    {
        var gestor = GestorDeUsuarios(conReportes: true);

        var dto = await Crear().EjecutarAsync(
            _entorno.ActorDe(gestor), new("lucia", "Lucía", Temporal, [_entorno.RolReportes.Id]), CancellationToken.None);

        Assert.Single(dto.Roles);
    }

    [Fact]
    public async Task Asigna_roles_reemplazando_los_anteriores()
    {
        var usuario = _entorno.AgregarUsuario("lucia", Temporal, [_entorno.RolReportes]);
        var operaciones = Rol.Crear("Operador", null, [OpcionMenu.Operaciones]);
        _entorno.Repos.Roles.Add(operaciones);

        var dto = await Asignar().EjecutarAsync(Admin(), usuario.Id, [operaciones.Id], CancellationToken.None);

        Assert.Equal("Operador", Assert.Single(dto.Roles).Nombre);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.RolesAsignados);
    }

    [Fact]
    public async Task Un_usuario_no_puede_cambiarse_sus_propios_roles()
    {
        var gestor = GestorDeUsuarios();

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Asignar().EjecutarAsync(_entorno.ActorDe(gestor), gestor.Id, [], CancellationToken.None));
    }

    [Fact]
    public async Task No_se_puede_gestionar_a_un_usuario_con_mas_permisos()
    {
        var gestor = GestorDeUsuarios();
        var actor = _entorno.ActorDe(gestor);

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Asignar().EjecutarAsync(actor, _entorno.Administrador.Id, [], CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Desactivar().EjecutarAsync(actor, _entorno.Administrador.Id, CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Editar().EjecutarAsync(actor, _entorno.Administrador.Id, new("Hackeado"), CancellationToken.None));
        Assert.True(_entorno.Administrador.Activo);
    }

    [Fact]
    public async Task Desactivar_revoca_todas_las_sesiones_del_usuario()
    {
        var usuario = _entorno.AgregarUsuario("lucia", Temporal, [_entorno.RolReportes]);
        var sesion1 = _entorno.AgregarSesion(usuario);
        var sesion2 = _entorno.AgregarSesion(usuario);

        await Desactivar().EjecutarAsync(Admin(), usuario.Id, CancellationToken.None);

        Assert.False(usuario.Activo);
        Assert.NotNull(sesion1.RevocadaEn);
        Assert.NotNull(sesion2.RevocadaEn);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.UsuarioDesactivado);
    }

    [Fact]
    public async Task Un_usuario_no_puede_desactivarse_a_si_mismo()
    {
        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Desactivar().EjecutarAsync(Admin(), _entorno.Administrador.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Se_puede_reactivar_a_un_usuario()
    {
        var usuario = _entorno.AgregarUsuario("lucia", Temporal, [_entorno.RolReportes]);
        usuario.Desactivar();

        await Activar().EjecutarAsync(Admin(), usuario.Id, CancellationToken.None);

        Assert.True(usuario.Activo);
    }

    [Fact]
    public async Task Edita_el_nombre_completo()
    {
        var usuario = _entorno.AgregarUsuario("lucia", Temporal, []);

        var dto = await Editar().EjecutarAsync(Admin(), usuario.Id, new("Lucía Nueva"), CancellationToken.None);

        Assert.Equal("Lucía Nueva", dto.NombreCompleto);
    }

    [Fact]
    public async Task Operar_sobre_un_usuario_inexistente_da_no_encontrado()
    {
        await Assert.ThrowsAsync<ExcepcionNoEncontrado>(
            () => Editar().EjecutarAsync(Admin(), Guid.NewGuid(), new("X"), CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionNoEncontrado>(
            () => new ObtenerUsuario(_entorno.Repos).EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Un_actor_desactivado_no_puede_ejecutar_operaciones()
    {
        var gestor = GestorDeUsuarios();
        var actor = _entorno.ActorDe(gestor);
        gestor.Desactivar();

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => Editar().EjecutarAsync(actor, _entorno.Administrador.Id, new("X"), CancellationToken.None));
    }

    [Fact]
    public async Task Lista_con_paginacion_y_valida_los_limites()
    {
        for (var i = 0; i < 5; i++)
        {
            _entorno.AgregarUsuario($"usuario{i}", Temporal, []);
        }

        var listar = new ListarUsuarios(_entorno.Repos);
        var pagina = await listar.EjecutarAsync(2, 2, CancellationToken.None);

        Assert.Equal(6, pagina.Total);
        Assert.Equal(2, pagina.Elementos.Count);
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => listar.EjecutarAsync(0, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ExcepcionDeValidacion>(() => listar.EjecutarAsync(1, 101, CancellationToken.None));
    }

    private Usuario GestorDeUsuarios(bool conReportes = false)
    {
        var opciones = conReportes
            ? new[] { OpcionMenu.SeguridadUsuarios, OpcionMenu.Reportes }
            : [OpcionMenu.SeguridadUsuarios];
        var rol = Rol.Crear($"Gestor{Guid.NewGuid():N}", null, opciones);
        _entorno.Repos.Roles.Add(rol);
        return _entorno.AgregarUsuario($"gestor{Guid.NewGuid():N}"[..12], Temporal, [rol]);
    }
}

public class MenuPruebas
{
    private readonly Entorno _entorno = new();

    [Fact]
    public async Task El_menu_es_la_union_de_las_opciones_de_los_roles_ordenada_y_sin_repetidos()
    {
        var a = Rol.Crear("A", null, [OpcionMenu.Reportes, OpcionMenu.Catalogos]);
        var b = Rol.Crear("B", null, [OpcionMenu.Reportes, OpcionMenu.SeguridadRoles]);
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, [a, b]);

        var menu = await new ObtenerMenuDeUsuario(_entorno.Repos, _entorno.Reloj).EjecutarAsync(usuario.Id, CancellationToken.None);

        Assert.Equal(["Catalogos", "Reportes", "Seguridad.Roles"], menu);
    }

    [Fact]
    public async Task El_administrador_ve_todas_las_opciones_del_catalogo()
    {
        var menu = await new ObtenerMenuDeUsuario(_entorno.Repos, _entorno.Reloj).EjecutarAsync(_entorno.Administrador.Id, CancellationToken.None);

        Assert.Equal(["Catalogos", "Operaciones", "Reportes", "Seguridad.Roles", "Seguridad.Usuarios"], menu.Order());
    }

    [Fact]
    public async Task El_menu_se_vacia_cuando_la_contrasena_caduca_aunque_la_sesion_siga_abierta()
    {
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, [_entorno.RolReportes]);
        var obtener = new ObtenerMenuDeUsuario(_entorno.Repos, _entorno.Reloj);
        Assert.Single(await obtener.EjecutarAsync(usuario.Id, CancellationToken.None));

        _entorno.Reloj.Avanzar(PoliticaDeVigenciaDeContrasena.Vigencia);

        Assert.Empty(await obtener.EjecutarAsync(usuario.Id, CancellationToken.None));
    }

    [Fact]
    public async Task El_menu_esta_vacio_para_usuarios_inactivos_inexistentes_o_con_cambio_pendiente()
    {
        var obtener = new ObtenerMenuDeUsuario(_entorno.Repos, _entorno.Reloj);
        var pendiente = _entorno.AgregarUsuario("pendiente", Entorno.ContrasenaValida, [_entorno.RolReportes], requiereCambio: true);
        var inactivo = _entorno.AgregarUsuario("inactivo", Entorno.ContrasenaValida, [_entorno.RolReportes]);
        inactivo.Desactivar();

        Assert.Empty(await obtener.EjecutarAsync(pendiente.Id, CancellationToken.None));
        Assert.Empty(await obtener.EjecutarAsync(inactivo.Id, CancellationToken.None));
        Assert.Empty(await obtener.EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
