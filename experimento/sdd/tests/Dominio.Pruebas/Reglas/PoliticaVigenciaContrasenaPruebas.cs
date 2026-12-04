using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class PoliticaVigenciaContrasenaPruebas
{
    private static readonly DateTime Cambiada = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly PoliticaVigenciaContrasena _politica = new(TimeSpan.FromDays(90));

    [Fact]
    public void No_esta_caducada_en_el_instante_exacto_del_limite() =>
        Assert.False(_politica.HaCaducado(Cambiada, Cambiada.AddDays(90)));

    [Fact]
    public void Esta_caducada_un_instante_despues_del_limite() =>
        Assert.True(_politica.HaCaducado(Cambiada, Cambiada.AddDays(90).AddTicks(1)));

    [Fact]
    public void No_esta_caducada_recien_establecida() =>
        Assert.False(_politica.HaCaducado(Cambiada, Cambiada));

    [Fact]
    public void Usa_la_vigencia_configurada()
    {
        var corta = new PoliticaVigenciaContrasena(TimeSpan.FromDays(1));

        Assert.True(corta.HaCaducado(Cambiada, Cambiada.AddDays(2)));
        Assert.False(_politica.HaCaducado(Cambiada, Cambiada.AddDays(2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Rechaza_una_vigencia_menor_que_un_dia(int dias) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaVigenciaContrasena(TimeSpan.FromDays(dias)));

    [Fact]
    public void Rechaza_una_vigencia_de_menos_de_un_dia() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PoliticaVigenciaContrasena(TimeSpan.FromHours(23)));
}
