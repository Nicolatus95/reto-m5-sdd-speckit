using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class PoliticaContrasenaPruebas
{
    private readonly PoliticaContrasena _politica = new();

    [Fact]
    public void Acepta_una_contrasena_valida() =>
        Assert.Empty(_politica.Validar("Zx9!kQm2#Lp7", "carlos"));

    [Theory]
    [InlineData("Zx9!kQm2#L", "Debe tener al menos 12")]
    [InlineData("zx9!kqm2#lp7", "mayúscula")]
    [InlineData("ZX9!KQM2#LP7", "minúscula")]
    [InlineData("Zx!!kQm!#LpW", "un número")]
    [InlineData("Zx9AkQm2BLp7", "un símbolo")]
    public void Rechaza_cada_regla_incumplida(string contrasena, string fragmento)
    {
        var errores = _politica.Validar(contrasena, "carlos");

        Assert.Contains(errores, e => e.Contains(fragmento, StringComparison.Ordinal));
    }

    [Fact]
    public void Rechaza_si_contiene_el_nombre_de_usuario()
    {
        var errores = _politica.Validar("Xx9!CARLOSq2#Lp", "carlos");

        Assert.Contains(errores, e => e.Contains("nombre de usuario", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Xpassword9!kQmZ")]
    [InlineData("Qw9!ADMINzkQmZ7")]
    [InlineData("Zx9!kQm2#Lp7finanzas")]
    public void Rechaza_palabras_triviales(string contrasena)
    {
        var errores = _politica.Validar(contrasena, "carlos");

        Assert.Contains(errores, e => e.Contains("común", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Zx9!kQmmmm2#Lp7")]
    [InlineData("Zx9!kQm2#Lpabcd7")]
    [InlineData("Zx9!kQm2#Lp4321w")]
    public void Rechaza_repeticiones_y_secuencias(string contrasena)
    {
        var errores = _politica.Validar(contrasena, "carlos");

        Assert.Contains(errores, e => e.Contains("repetidos", StringComparison.Ordinal));
    }

    [Fact]
    public void Rechaza_mas_de_128_caracteres()
    {
        var larga = "Zx9!kQm" + string.Concat(Enumerable.Repeat("Lp7#", 33));

        var errores = _politica.Validar(larga, "carlos");

        Assert.Contains(errores, e => e.Contains("128", StringComparison.Ordinal));
    }

    [Fact]
    public void Rechaza_vacia() =>
        Assert.NotEmpty(_politica.Validar("", "carlos"));
}
