namespace Dominio.Reglas;

public class PoliticaVigenciaContrasena
{
    private readonly TimeSpan _vigencia;

    public PoliticaVigenciaContrasena(TimeSpan vigencia)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(vigencia, TimeSpan.FromDays(1));
        _vigencia = vigencia;
    }

    public bool HaCaducado(DateTime contrasenaCambiadaUtc, DateTime ahoraUtc) =>
        ahoraUtc > contrasenaCambiadaUtc + _vigencia;
}
