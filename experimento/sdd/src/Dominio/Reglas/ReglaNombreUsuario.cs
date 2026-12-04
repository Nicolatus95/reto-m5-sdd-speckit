using System.Text.RegularExpressions;

namespace Dominio.Reglas;

public static partial class ReglaNombreUsuario
{
    public const int LongitudMinima = 3;
    public const int LongitudMaxima = 50;
    public const string MarcadorInvalido = "(formato inválido)";

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex Permitidos();

    public static bool EsValido(string? nombreUsuario) =>
        nombreUsuario is not null
        && nombreUsuario.Length is >= LongitudMinima and <= LongitudMaxima
        && Permitidos().IsMatch(nombreUsuario);

    public static string Normalizar(string nombreUsuario) => nombreUsuario.ToUpperInvariant();
}
