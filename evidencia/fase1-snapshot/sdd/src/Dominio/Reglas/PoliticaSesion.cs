namespace Dominio.Reglas;

public class PoliticaSesion(TimeSpan inactividad, TimeSpan duracionMaxima, TimeSpan? frecuenciaActividad = null)
{
    private readonly TimeSpan _frecuenciaActividad = frecuenciaActividad ?? TimeSpan.FromMinutes(1);

    public TimeSpan Inactividad => inactividad;

    public DateTime CalcularExpiracion(DateTime inicioUtc) => inicioUtc + duracionMaxima;

    public bool EsVigente(DateTime ultimaActividadUtc, DateTime expiraUtc, DateTime? cerradaUtc, DateTime ahoraUtc) =>
        cerradaUtc is null
        && ahoraUtc < expiraUtc
        && ahoraUtc - ultimaActividadUtc < inactividad;

    public bool DebeActualizarActividad(DateTime ultimaActividadUtc, DateTime ahoraUtc) =>
        ahoraUtc - ultimaActividadUtc >= _frecuenciaActividad;
}
