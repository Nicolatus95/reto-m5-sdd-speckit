namespace Dominio.Reglas;

public class PoliticaBloqueo(int intentosMaximos, TimeSpan duracion)
{
    public bool DebeBloquear(int intentosFallidos) => intentosFallidos >= intentosMaximos;

    public DateTime CalcularFin(DateTime ahoraUtc) => ahoraUtc + duracion;
}
