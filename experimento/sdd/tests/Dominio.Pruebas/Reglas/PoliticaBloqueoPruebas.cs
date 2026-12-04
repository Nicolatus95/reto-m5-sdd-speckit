using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class PoliticaBloqueoPruebas
{
    private readonly PoliticaBloqueo _politica = new(5, TimeSpan.FromMinutes(15));

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void Bloquea_exactamente_al_quinto_intento(int intentos, bool esperado) =>
        Assert.Equal(esperado, _politica.DebeBloquear(intentos));

    [Fact]
    public void Calcula_el_fin_del_bloqueo()
    {
        var ahora = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

        Assert.Equal(ahora.AddMinutes(15), _politica.CalcularFin(ahora));
    }
}
