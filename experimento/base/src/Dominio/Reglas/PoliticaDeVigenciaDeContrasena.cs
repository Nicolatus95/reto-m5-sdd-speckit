namespace Seguridad.Dominio.Reglas;

public static class PoliticaDeVigenciaDeContrasena
{
    public const int VigenciaDias = 90;
    public static readonly TimeSpan Vigencia = TimeSpan.FromDays(VigenciaDias);

    public static bool HaCaducado(DateTimeOffset cambiadaEn, DateTimeOffset ahora) => ahora >= cambiadaEn + Vigencia;
}
