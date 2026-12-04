using Aplicacion.Comun;
using Aplicacion.Menu;
using Aplicacion.Pruebas.Dobles;
using Dominio.Constantes;

namespace Aplicacion.Pruebas.Menu;

public class ObtenerMenuDeUsuarioPruebas
{
    private readonly EscenarioPrueba _e = new();

    private ObtenerMenuDeUsuario Caso() => new(_e.Usuarios);

    [Fact]
    public async Task Sin_roles_el_menu_esta_vacio()
    {
        var usuario = _e.CrearUsuario("carlos");

        var resultado = await Caso().EjecutarAsync(usuario.Id);

        Assert.True(resultado.EsExitoso);
        Assert.Empty(resultado.Valor);
    }

    [Fact]
    public async Task Con_un_rol_devuelve_sus_opciones_con_nombre()
    {
        var usuario = _e.CrearUsuario("carlos", roles: _e.CrearRol("Consulta", OpcionesMenu.Reportes));

        var resultado = await Caso().EjecutarAsync(usuario.Id);

        var opcion = Assert.Single(resultado.Valor);
        Assert.Equal(OpcionesMenu.Reportes, opcion.Codigo);
        Assert.Equal("Reportes", opcion.Nombre);
    }

    [Fact]
    public async Task Con_varios_roles_devuelve_la_union_sin_repeticiones_en_orden_del_catalogo()
    {
        var uno = _e.CrearRol("Uno", OpcionesMenu.Reportes, OpcionesMenu.Catalogos);
        var dos = _e.CrearRol("Dos", OpcionesMenu.Catalogos, OpcionesMenu.SeguridadRoles);
        var usuario = _e.CrearUsuario("carlos", roles: [uno, dos]);

        var resultado = await Caso().EjecutarAsync(usuario.Id);

        Assert.Equal(
            [OpcionesMenu.Catalogos, OpcionesMenu.Reportes, OpcionesMenu.SeguridadRoles],
            resultado.Valor.Select(o => o.Codigo));
    }

    [Fact]
    public async Task Un_cambio_en_las_opciones_del_rol_se_refleja_en_la_siguiente_llamada()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        var usuario = _e.CrearUsuario("carlos", roles: rol);
        Assert.Equal([OpcionesMenu.Reportes], (await Caso().EjecutarAsync(usuario.Id)).Valor.Select(o => o.Codigo));

        rol.Editar("Consulta", [OpcionesMenu.Operaciones]);

        Assert.Equal([OpcionesMenu.Operaciones], (await Caso().EjecutarAsync(usuario.Id)).Valor.Select(o => o.Codigo));
    }

    [Fact]
    public async Task Un_usuario_desactivado_o_inexistente_no_tiene_menu()
    {
        var baja = _e.CrearUsuario("baja", activo: false);

        Assert.Equal(TipoError.NoAutenticado, (await Caso().EjecutarAsync(baja.Id)).Error!.Tipo);
        Assert.Equal(TipoError.NoAutenticado, (await Caso().EjecutarAsync(Guid.NewGuid())).Error!.Tipo);
    }
}
