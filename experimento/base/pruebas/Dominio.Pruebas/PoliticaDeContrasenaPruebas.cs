using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Pruebas;

public class PoliticaDeContrasenaPruebas
{
    [Fact]
    public void Acepta_contrasena_que_cumple_todas_las_reglas()
    {
        Assert.Empty(PoliticaDeContrasena.Evaluar("Segura#Clave2026", "maria"));
    }

    [Theory]
    [InlineData(null, "obligatoria")]
    [InlineData("", "obligatoria")]
    [InlineData("Ab1#corta", "al menos")]
    [InlineData("sin-mayuscula-1#abc", "mayúscula")]
    [InlineData("SIN-MINUSCULA-1#ABC", "minúscula")]
    [InlineData("SinNumero#Abcdefgh", "número")]
    [InlineData("SinSimbolo1Abcdefgh", "símbolo")]
    [InlineData("Maria#Clave2026Ab", "nombre de usuario")]
    public void Rechaza_contrasenas_que_incumplen(string? contrasena, string fragmentoDelError)
    {
        var errores = PoliticaDeContrasena.Evaluar(contrasena, "maria");

        Assert.Contains(errores, e => e.Contains(fragmentoDelError, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rechaza_contrasenas_demasiado_largas()
    {
        var contrasena = "Aa1#" + new string('x', PoliticaDeContrasena.LongitudMaxima);

        Assert.Contains(PoliticaDeContrasena.Evaluar(contrasena, "maria"), e => e.Contains("como máximo"));
    }

    [Fact]
    public void Validar_lanza_excepcion_de_validacion_con_los_detalles()
    {
        var excepcion = Assert.Throws<ExcepcionDeValidacion>(() => PoliticaDeContrasena.Validar("abc", "maria"));

        Assert.NotEmpty(excepcion.Detalles);
    }
}
