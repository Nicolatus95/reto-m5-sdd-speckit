using Dominio.Entidades;
using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class PoliticaHistorialContrasenaPruebas
{
    private static readonly DateTime Base = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private static List<ContrasenaHistorica> Historial(params string[] hashes) =>
        hashes.Select((hash, indice) => ContrasenaHistorica.Crear(Guid.NewGuid(), hash, Base.AddDays(indice))).ToList();

    [Fact]
    public void Los_recientes_son_la_actual_mas_las_anteriores_mas_nuevas()
    {
        var politica = new PoliticaHistorialContrasena(3);

        var recientes = politica.SeleccionarRecientes("actual", Historial("a1", "a2", "a3", "a4"));

        Assert.Equal(["actual", "a4", "a3"], recientes);
    }

    [Fact]
    public void Con_cantidad_uno_solo_cuenta_la_actual()
    {
        var politica = new PoliticaHistorialContrasena(1);

        Assert.Equal(["actual"], politica.SeleccionarRecientes("actual", Historial("a1", "a2")));
    }

    [Fact]
    public void Con_menos_anteriores_que_el_maximo_cuentan_todas()
    {
        var politica = new PoliticaHistorialContrasena(5);

        Assert.Equal(["actual", "a2", "a1"], politica.SeleccionarRecientes("actual", Historial("a1", "a2")));
    }

    [Fact]
    public void Sin_historial_solo_cuenta_la_actual() =>
        Assert.Equal(["actual"], new PoliticaHistorialContrasena(5).SeleccionarRecientes("actual", []));

    [Fact]
    public void Es_reutilizada_si_el_predicado_coincide_con_algun_reciente()
    {
        var politica = new PoliticaHistorialContrasena(5);

        Assert.True(politica.EsReutilizada(["actual", "a2"], hash => hash == "a2"));
        Assert.False(politica.EsReutilizada(["actual", "a2"], hash => hash == "otra"));
    }

    [Fact]
    public void Los_sobrantes_son_los_mas_antiguos_hasta_dejar_cantidad_menos_uno()
    {
        var politica = new PoliticaHistorialContrasena(3);
        var historial = Historial("a1", "a2", "a3", "a4");

        var sobrantes = politica.SeleccionarSobrantes(historial);

        Assert.Equal(["a1", "a2"], sobrantes.Select(s => s.HashContrasena).OrderBy(h => h));
    }

    [Fact]
    public void Con_cantidad_uno_todo_el_historial_sobra()
    {
        var historial = Historial("a1", "a2");

        Assert.Equal(2, new PoliticaHistorialContrasena(1).SeleccionarSobrantes(historial).Count);
    }

    [Fact]
    public void No_sobra_nada_si_cabe_en_el_maximo() =>
        Assert.Empty(new PoliticaHistorialContrasena(5).SeleccionarSobrantes(Historial("a1", "a2", "a3", "a4")));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rechaza_una_cantidad_menor_que_uno(int cantidad) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaHistorialContrasena(cantidad));
}
