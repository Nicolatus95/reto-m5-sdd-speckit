using Seguridad.Dominio.Excepciones;

namespace Seguridad.Dominio.Reglas;

public static class PoliticaDeContrasena
{
    public const int LongitudMinima = 12;
    public const int LongitudMaxima = 128;

    public static IReadOnlyList<string> Evaluar(string? contrasena, string? nombreUsuario)
    {
        var errores = new List<string>();

        if (string.IsNullOrEmpty(contrasena))
        {
            errores.Add("La contraseña es obligatoria.");
            return errores;
        }

        if (contrasena.Length < LongitudMinima)
        {
            errores.Add($"La contraseña debe tener al menos {LongitudMinima} caracteres.");
        }

        if (contrasena.Length > LongitudMaxima)
        {
            errores.Add($"La contraseña admite como máximo {LongitudMaxima} caracteres.");
        }

        if (!contrasena.Any(char.IsUpper))
        {
            errores.Add("La contraseña debe incluir una mayúscula.");
        }

        if (!contrasena.Any(char.IsLower))
        {
            errores.Add("La contraseña debe incluir una minúscula.");
        }

        if (!contrasena.Any(char.IsDigit))
        {
            errores.Add("La contraseña debe incluir un número.");
        }

        if (!contrasena.Any(c => !char.IsLetterOrDigit(c)))
        {
            errores.Add("La contraseña debe incluir un símbolo.");
        }

        if (!string.IsNullOrWhiteSpace(nombreUsuario)
            && contrasena.Contains(nombreUsuario.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            errores.Add("La contraseña no debe contener el nombre de usuario.");
        }

        return errores;
    }

    public static void Validar(string? contrasena, string? nombreUsuario)
    {
        var errores = Evaluar(contrasena, nombreUsuario);
        if (errores.Count > 0)
        {
            throw new ExcepcionDeValidacion("La contraseña no cumple la política de seguridad.", errores);
        }
    }
}
