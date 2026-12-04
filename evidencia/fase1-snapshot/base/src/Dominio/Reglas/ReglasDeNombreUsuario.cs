using System.Text.RegularExpressions;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Dominio.Reglas;

public static partial class ReglasDeNombreUsuario
{
    public const int LongitudMinima = 3;
    public const int LongitudMaxima = 50;

    [GeneratedRegex("^[a-z0-9._-]+$")]
    private static partial Regex FormatoValido();

    public static string Normalizar(string? nombreUsuario)
    {
        var normalizado = nombreUsuario?.Trim().ToLowerInvariant() ?? string.Empty;

        if (normalizado.Length is < LongitudMinima or > LongitudMaxima || !FormatoValido().IsMatch(normalizado))
        {
            throw new ExcepcionDeValidacion(
                $"El nombre de usuario debe tener entre {LongitudMinima} y {LongitudMaxima} caracteres " +
                "y solo admite letras, números, punto, guion y guion bajo.");
        }

        return normalizado;
    }
}
