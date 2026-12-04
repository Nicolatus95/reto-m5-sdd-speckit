namespace Api.Pruebas.Apoyo;

public class LectorContratoPruebas
{
    [Fact]
    public void Lee_las_15_operaciones_del_contrato()
    {
        var operaciones = LectorContrato.Leer();

        Assert.Equal(15, operaciones.Count);
        Assert.Equal(15, operaciones.Select(o => (o.Ruta, o.Metodo)).Distinct().Count());
    }

    [Fact]
    public void Extrae_la_opcion_de_menu_y_las_operaciones_de_solo_sesion()
    {
        var operaciones = LectorContrato.Leer();

        Assert.Equal(
            "Seguridad.Usuarios",
            operaciones.Single(o => o is { Ruta: "/api/usuarios/{id}/roles", Metodo: "PUT" }).OpcionMenu);
        Assert.Equal(
            "Seguridad.Roles",
            operaciones.Single(o => o is { Ruta: "/api/opciones-menu", Metodo: "GET" }).OpcionMenu);
        Assert.True(operaciones.Single(o => o is { Ruta: "/api/menu", Metodo: "GET" }).SoloSesion);
        Assert.Equal(3, operaciones.Count(o => o.SoloSesion));
    }

    [Fact]
    public void El_inicio_de_sesion_no_exige_opcion_ni_es_de_solo_sesion()
    {
        var inicio = LectorContrato.Leer().Single(o => o.Ruta == "/api/autenticacion/iniciar-sesion");

        Assert.Null(inicio.OpcionMenu);
        Assert.False(inicio.SoloSesion);
        Assert.Equal("POST", inicio.Metodo);
    }

    [Fact]
    public void Analiza_un_texto_pequeno()
    {
        var operaciones = LectorContrato.Analizar(
        [
            "paths:",
            "  /a:",
            "    get:",
            "      x-opcion-menu: Reportes",
            "    post:",
            "      x-solo-sesion: true",
            "components:",
            "  /ignorada:",
            "    get:",
        ]);

        Assert.Equal(2, operaciones.Count);
        Assert.Equal("Reportes", operaciones[0].OpcionMenu);
        Assert.True(operaciones[1].SoloSesion);
    }
}
