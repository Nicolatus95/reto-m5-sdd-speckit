using System.Globalization;
using System.Text;

namespace Dominio.Reglas;

public class PoliticaContrasena(int longitudMinima = 12, int longitudMaxima = 128)
{
    private static readonly string[] PalabrasProhibidas =
    [
        "password", "contrasena", "qwerty", "admin", "welcome",
        "letmein", "changeme", "123456", "abcdef", "finanzas",
    ];

    private const int LargoSecuencia = 4;

    public IReadOnlyList<string> Validar(string? contrasena, string? nombreUsuario)
    {
        var errores = new List<string>();
        if (string.IsNullOrEmpty(contrasena))
        {
            errores.Add("La contraseña es obligatoria.");
            return errores;
        }

        if (contrasena.Length < longitudMinima)
        {
            errores.Add($"Debe tener al menos {longitudMinima} caracteres.");
        }

        if (contrasena.Length > longitudMaxima)
        {
            errores.Add($"No debe superar {longitudMaxima} caracteres.");
        }

        if (!contrasena.Any(char.IsUpper))
        {
            errores.Add("Debe incluir una letra mayúscula.");
        }

        if (!contrasena.Any(char.IsLower))
        {
            errores.Add("Debe incluir una letra minúscula.");
        }

        if (!contrasena.Any(char.IsDigit))
        {
            errores.Add("Debe incluir un número.");
        }

        if (!contrasena.Any(c => !char.IsLetterOrDigit(c)))
        {
            errores.Add("Debe incluir un símbolo.");
        }

        var normalizada = QuitarAcentos(contrasena).ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(nombreUsuario)
            && normalizada.Contains(QuitarAcentos(nombreUsuario).ToLowerInvariant(), StringComparison.Ordinal))
        {
            errores.Add("No debe contener el nombre de usuario.");
        }

        if (PalabrasProhibidas.Any(p => normalizada.Contains(p, StringComparison.Ordinal)))
        {
            errores.Add("Contiene una palabra o secuencia demasiado común.");
        }

        if (TieneRepeticiones(normalizada) || TieneSecuencias(normalizada))
        {
            errores.Add("No debe tener caracteres repetidos ni secuencias consecutivas obvias.");
        }

        return errores;
    }

    private static string QuitarAcentos(string texto)
    {
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool TieneRepeticiones(string texto)
    {
        var racha = 1;
        for (var i = 1; i < texto.Length; i++)
        {
            racha = texto[i] == texto[i - 1] ? racha + 1 : 1;
            if (racha >= LargoSecuencia)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TieneSecuencias(string texto)
    {
        var ascendente = 1;
        var descendente = 1;
        for (var i = 1; i < texto.Length; i++)
        {
            var sonAlfanumericos = char.IsLetterOrDigit(texto[i]) && char.IsLetterOrDigit(texto[i - 1]);
            var diferencia = texto[i] - texto[i - 1];
            ascendente = sonAlfanumericos && diferencia == 1 ? ascendente + 1 : 1;
            descendente = sonAlfanumericos && diferencia == -1 ? descendente + 1 : 1;
            if (ascendente >= LargoSecuencia || descendente >= LargoSecuencia)
            {
                return true;
            }
        }

        return false;
    }
}
