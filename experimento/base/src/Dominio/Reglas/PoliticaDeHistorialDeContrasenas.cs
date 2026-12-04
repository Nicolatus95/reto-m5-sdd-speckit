namespace Seguridad.Dominio.Reglas;

public static class PoliticaDeHistorialDeContrasenas
{
    /// <summary>Contraseñas que no se pueden repetir: la actual más las anteriores.</summary>
    public const int Recordadas = 5;

    public const int AnterioresConservadas = Recordadas - 1;
}
