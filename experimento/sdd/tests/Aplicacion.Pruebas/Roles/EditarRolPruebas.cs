using Aplicacion.Comun;
using Aplicacion.Menu;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Roles;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Roles;

public class EditarRolPruebas
{
    private readonly EscenarioPrueba _e = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin");

    private EditarRol Caso() => new(_e.Roles, _e.Unidad, _e.Protector, _e.Registro);

    [Fact]
    public async Task Edita_nombre_y_opciones_y_registra_el_evento()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        _e.CrearAdministrador();

        var resultado = await Caso().EjecutarAsync(
            rol.Id, new SolicitudRolComando("Consulta ampliada", [OpcionesMenu.Reportes, OpcionesMenu.Operaciones]), _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("Consulta ampliada", rol.Nombre);
        Assert.Equal([OpcionesMenu.Operaciones, OpcionesMenu.Reportes], resultado.Valor.Opciones);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.EdicionRol, evento.Accion);
        Assert.Equal(rol.Id, evento.ObjetivoId);
    }

    [Fact]
    public async Task El_cambio_aplica_a_todos_los_usuarios_del_rol_en_su_siguiente_menu()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        var usuario = _e.CrearUsuario("carlos", roles: rol);
        _e.CrearAdministrador();

        await Caso().EjecutarAsync(rol.Id, new SolicitudRolComando("Consulta", [OpcionesMenu.Catalogos]), _actor);

        var menu = await new ObtenerMenuDeUsuario(_e.Usuarios).EjecutarAsync(usuario.Id);
        Assert.Equal([OpcionesMenu.Catalogos], menu.Valor.Select(o => o.Codigo));
    }

    [Fact]
    public async Task Rechaza_un_rol_inexistente()
    {
        var resultado = await Caso().EjecutarAsync(Guid.NewGuid(), new SolicitudRolComando("X", [OpcionesMenu.Reportes]), _actor);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task Rechaza_el_nombre_de_otro_rol_pero_permite_conservar_el_propio()
    {
        var uno = _e.CrearRol("Uno", OpcionesMenu.Reportes);
        _e.CrearRol("Dos", OpcionesMenu.Catalogos);
        _e.CrearAdministrador();

        var choque = await Caso().EjecutarAsync(uno.Id, new SolicitudRolComando("dos", [OpcionesMenu.Reportes]), _actor);
        var propio = await Caso().EjecutarAsync(uno.Id, new SolicitudRolComando("UNO", [OpcionesMenu.Reportes]), _actor);

        Assert.Equal(TipoError.Conflicto, choque.Error!.Tipo);
        Assert.True(propio.EsExitoso);
    }

    [Fact]
    public async Task Rechaza_opciones_invalidas_sin_modificar_el_rol()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);

        var resultado = await Caso().EjecutarAsync(rol.Id, new SolicitudRolComando("Consulta", ["Inexistente"]), _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal([OpcionesMenu.Reportes], rol.Opciones);
    }

    [Fact]
    public async Task Rechaza_y_revierte_si_el_cambio_deja_al_sistema_sin_administrador()
    {
        var rolAdmin = _e.CrearRolAdministrador();
        _e.CrearUsuario("unico", roles: rolAdmin);

        var resultado = await Caso().EjecutarAsync(
            rolAdmin.Id, new SolicitudRolComando("Administrador", [OpcionesMenu.SeguridadUsuarios]), _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Equivalent(new[] { OpcionesMenu.SeguridadUsuarios, OpcionesMenu.SeguridadRoles }, rolAdmin.Opciones);
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Permite_quitar_opciones_de_seguridad_si_otro_administrador_conserva_el_acceso()
    {
        var rolAdmin = _e.CrearRolAdministrador("Administrador A");
        _e.CrearUsuario("uno", roles: rolAdmin);
        _e.CrearAdministrador("dos");

        var resultado = await Caso().EjecutarAsync(
            rolAdmin.Id, new SolicitudRolComando("Administrador A", [OpcionesMenu.Reportes]), _actor);

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task Un_conflicto_de_concurrencia_al_guardar_devuelve_conflicto()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        _e.CrearAdministrador();
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Caso().EjecutarAsync(rol.Id, new SolicitudRolComando("Consulta", [OpcionesMenu.Catalogos]), _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Equal([OpcionesMenu.Reportes], rol.Opciones);
    }
}
