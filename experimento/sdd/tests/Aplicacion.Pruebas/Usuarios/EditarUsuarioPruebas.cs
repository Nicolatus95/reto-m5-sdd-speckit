using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Usuarios;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Usuarios;

public class EditarUsuarioPruebas
{
    private readonly EscenarioPrueba _e = new();

    private EditarUsuario Caso() => new(_e.Usuarios, _e.Sesiones, _e.Unidad, _e.Protector, _e.Registro, _e.Reloj);

    private Actor ActorAdmin(Usuario? admin = null)
    {
        admin ??= _e.CrearAdministrador("actor");
        return new Actor(admin.Id, admin.NombreUsuario);
    }

    [Fact]
    public async Task Edita_el_nombre_completo_y_registra_el_evento()
    {
        var actor = ActorAdmin();
        var usuario = _e.CrearUsuario("carlos");

        var resultado = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando("  Carlos Nuevo  ", true), actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("Carlos Nuevo", usuario.NombreCompleto);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.EdicionUsuario, evento.Accion);
        Assert.Equal(usuario.Id, evento.ObjetivoId);
    }

    [Fact]
    public async Task Sin_cambios_no_registra_eventos()
    {
        var actor = ActorAdmin();
        var usuario = _e.CrearUsuario("carlos");

        var resultado = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando(usuario.NombreCompleto, true), actor);

        Assert.True(resultado.EsExitoso);
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Desactivar_cierra_todas_sus_sesiones_con_el_motivo_y_conserva_el_registro()
    {
        var actor = ActorAdmin();
        var usuario = _e.CrearUsuario("carlos", roles: _e.CrearRol("Consulta", OpcionesMenu.Reportes));
        var (primera, tokenUno) = _e.AbrirSesion(usuario);
        var (segunda, _) = _e.AbrirSesion(usuario);

        var resultado = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando(usuario.NombreCompleto, false), actor);

        Assert.True(resultado.EsExitoso);
        Assert.False(usuario.Activo);
        Assert.All(new[] { primera, segunda }, s => Assert.Equal(MotivoCierreSesion.UsuarioDesactivado, s.MotivoCierre));
        Assert.Contains(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.DesactivacionUsuario);
        var validar = new ValidarSesion(_e.Sesiones, _e.Usuarios, _e.Unidad, _e.Tokens, _e.PoliticaSesion, _e.PoliticaVigenciaContrasena, _e.Reloj);
        Assert.False((await validar.EjecutarAsync(tokenUno)).EsExitoso);
        Assert.Contains(usuario, _e.Almacen.Usuarios);
    }

    [Fact]
    public async Task Reactivar_conserva_roles_y_registra_la_reactivacion()
    {
        var actor = ActorAdmin();
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        var usuario = _e.CrearUsuario("carlos", activo: false, roles: rol);

        var resultado = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando(usuario.NombreCompleto, true), actor);

        Assert.True(resultado.EsExitoso);
        Assert.True(usuario.Activo);
        Assert.Equal([rol.Id], usuario.Roles.Select(r => r.Id));
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.ReactivacionUsuario, evento.Accion);
    }

    [Fact]
    public async Task Rechaza_la_autodesactivacion_aunque_haya_otros_administradores()
    {
        var actorUsuario = _e.CrearAdministrador("yoadmin");
        _e.CrearAdministrador("otro");

        var resultado = await Caso().EjecutarAsync(
            actorUsuario.Id, new EditarUsuarioComando(actorUsuario.NombreCompleto, false), ActorAdmin(actorUsuario));

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.True(actorUsuario.Activo);
    }

    [Fact]
    public async Task Rechaza_y_revierte_la_desactivacion_del_ultimo_administrador()
    {
        var unico = _e.CrearAdministrador("unico");
        var (sesion, _) = _e.AbrirSesion(unico);
        var otroActor = new Actor(Guid.NewGuid(), "externo");

        var resultado = await Caso().EjecutarAsync(unico.Id, new EditarUsuarioComando(unico.NombreCompleto, false), otroActor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.True(unico.Activo);
        Assert.Null(sesion.CerradaUtc);
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Permite_desactivar_a_un_administrador_si_queda_otro()
    {
        var uno = _e.CrearAdministrador("uno");
        var dos = _e.CrearAdministrador("dos");

        var resultado = await Caso().EjecutarAsync(uno.Id, new EditarUsuarioComando(uno.NombreCompleto, false), ActorAdmin(dos));

        Assert.True(resultado.EsExitoso);
        Assert.False(uno.Activo);
    }

    [Fact]
    public async Task Rechaza_un_usuario_inexistente_y_datos_invalidos()
    {
        var actor = ActorAdmin();
        var usuario = _e.CrearUsuario("carlos");

        Assert.Equal(
            TipoError.NoEncontrado,
            (await Caso().EjecutarAsync(Guid.NewGuid(), new EditarUsuarioComando("X", true), actor)).Error!.Tipo);
        var invalido = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando(" ", null), actor);
        Assert.Equal(TipoError.Validacion, invalido.Error!.Tipo);
        Assert.True(invalido.Error.Detalles!.ContainsKey("nombreCompleto"));
        Assert.True(invalido.Error.Detalles.ContainsKey("activo"));
    }

    [Fact]
    public async Task Un_conflicto_de_concurrencia_revierte_y_devuelve_conflicto()
    {
        var actor = ActorAdmin();
        var usuario = _e.CrearUsuario("carlos");
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Caso().EjecutarAsync(usuario.Id, new EditarUsuarioComando("Otro nombre", true), actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Equal("carlos", usuario.NombreCompleto);
    }
}
