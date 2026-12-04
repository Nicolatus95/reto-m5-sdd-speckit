namespace Seguridad.Dominio.Reglas;

public static class PoliticaDeBloqueo
{
    public const int IntentosMaximos = 5;
    public static readonly TimeSpan Duracion = TimeSpan.FromMinutes(15);
}
