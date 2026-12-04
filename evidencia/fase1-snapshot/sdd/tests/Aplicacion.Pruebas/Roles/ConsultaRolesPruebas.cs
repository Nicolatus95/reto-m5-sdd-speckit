using Aplicacion.Comun;
using Aplicacion.Menu;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Roles;
using Dominio.Constantes;

namespace Aplicacion.Pruebas.Roles;

public class ConsultaRolesPruebas
{
    private readonly EscenarioPrueba _e = new();

    [Fact]
    public async Task Consulta_un_rol_con_sus_opciones()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes, OpcionesMenu.Catalogos);

        var resultado = await new ConsultarRol(_e.Roles).EjecutarAsync(rol.Id);

        Assert.Equal("Consulta", resultado.Valor.Nombre);
        Assert.Equal([OpcionesMenu.Catalogos, OpcionesMenu.Reportes], resultado.Valor.Opciones);
    }

    [Fact]
    public async Task Un_rol_inexistente_devuelve_no_encontrado()
    {
        var resultado = await new ConsultarRol(_e.Roles).EjecutarAsync(Guid.NewGuid());

        Assert.Equal(TipoError.NoEncontrado, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task Lista_paginado_y_ordenado_por_nombre()
    {
        foreach (var nombre in new[] { "Delta", "Alfa", "Charlie", "Bravo", "Eco" })
        {
            _e.CrearRol(nombre, OpcionesMenu.Reportes);
        }

        var resultado = await new ListarRoles(_e.Roles).EjecutarAsync(2, 2);

        Assert.Equal(5, resultado.Valor.Total);
        Assert.Equal(2, resultado.Valor.NumeroPagina);
        Assert.Equal(["Charlie", "Delta"], resultado.Valor.Elementos.Select(r => r.Nombre));
    }

    [Fact]
    public async Task Usa_valores_por_defecto_de_paginacion()
    {
        _e.CrearRol("Alfa", OpcionesMenu.Reportes);

        var resultado = await new ListarRoles(_e.Roles).EjecutarAsync(null, null);

        Assert.Equal(1, resultado.Valor.NumeroPagina);
        Assert.Equal(20, resultado.Valor.Tamano);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Rechaza_parametros_de_pagina_fuera_de_rango(int pagina, int tamano)
    {
        var resultado = await new ListarRoles(_e.Roles).EjecutarAsync(pagina, tamano);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
    }

    [Fact]
    public void Lista_el_catalogo_completo_de_opciones()
    {
        var opciones = new ListarOpcionesMenu().Ejecutar();

        Assert.Equal(OpcionesMenu.Todas, opciones.Select(o => o.Codigo));
        Assert.All(opciones, o => Assert.False(string.IsNullOrWhiteSpace(o.Nombre)));
    }
}
