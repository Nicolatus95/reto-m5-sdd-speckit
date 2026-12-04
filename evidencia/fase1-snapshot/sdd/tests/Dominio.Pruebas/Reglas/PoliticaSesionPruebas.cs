using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class PoliticaSesionPruebas
{
    private static readonly DateTime Inicio = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly PoliticaSesion _politica = new(TimeSpan.FromMinutes(30), TimeSpan.FromHours(8));

    [Fact]
    public void Calcula_la_expiracion_absoluta() =>
        Assert.Equal(Inicio.AddHours(8), _politica.CalcularExpiracion(Inicio));

    [Fact]
    public void Es_vigente_dentro_de_los_limites() =>
        Assert.True(_politica.EsVigente(Inicio, Inicio.AddHours(8), null, Inicio.AddMinutes(29)));

    [Fact]
    public void Vence_por_inactividad_en_el_limite_exacto() =>
        Assert.False(_politica.EsVigente(Inicio, Inicio.AddHours(8), null, Inicio.AddMinutes(30)));

    [Fact]
    public void Vence_por_duracion_absoluta_aunque_haya_actividad()
    {
        var expira = _politica.CalcularExpiracion(Inicio);
        var ultima = expira.AddMinutes(-1);

        Assert.True(_politica.EsVigente(ultima, expira, null, expira.AddSeconds(-1)));
        Assert.False(_politica.EsVigente(ultima, expira, null, expira));
    }

    [Fact]
    public void Una_sesion_cerrada_no_es_vigente() =>
        Assert.False(_politica.EsVigente(Inicio, Inicio.AddHours(8), Inicio.AddMinutes(1), Inicio.AddMinutes(2)));

    [Fact]
    public void Actualiza_la_actividad_solo_desde_un_minuto()
    {
        Assert.False(_politica.DebeActualizarActividad(Inicio, Inicio.AddSeconds(59)));
        Assert.True(_politica.DebeActualizarActividad(Inicio, Inicio.AddMinutes(1)));
    }
}
