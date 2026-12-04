using Microsoft.Extensions.Options;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Infraestructura.Seguridad;

namespace Seguridad.Infraestructura.Pruebas;

public class HasheadorContrasenaPruebas
{
    private static HasheadorContrasenaPbkdf2 Crear(int iteraciones = 10_000) =>
        new(Options.Create(new OpcionesHash { Iteraciones = iteraciones }));

    [Fact]
    public void El_hash_no_contiene_la_contrasena_y_verifica_la_correcta()
    {
        var hasheador = Crear();

        var hash = hasheador.Hashear("Contrasena#Segura1");

        Assert.DoesNotContain("Contrasena", hash);
        Assert.Equal(ResultadoVerificacionContrasena.Correcta, hasheador.Verificar(hash, "Contrasena#Segura1"));
        Assert.Equal(ResultadoVerificacionContrasena.Incorrecta, hasheador.Verificar(hash, "contrasena#segura1"));
    }

    [Fact]
    public void Cada_hash_usa_una_sal_distinta()
    {
        var hasheador = Crear();

        Assert.NotEqual(hasheador.Hashear("Misma#Clave12345"), hasheador.Hashear("Misma#Clave12345"));
    }

    [Fact]
    public void Indica_cuando_el_hash_fue_generado_con_menos_iteraciones_que_las_actuales()
    {
        var hashViejo = Crear(10_000).Hashear("Contrasena#Segura1");

        Assert.Equal(
            ResultadoVerificacionContrasena.CorrectaConHashObsoleto,
            Crear(20_000).Verificar(hashViejo, "Contrasena#Segura1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("texto-plano")]
    [InlineData("v1.pbkdf2-sha512$abc$AAAA$AAAA")]
    [InlineData("v1.pbkdf2-sha512$10000$no-es-base64$AAAA")]
    [InlineData("otro$10000$AAAA$AAAA")]
    [InlineData("v1.pbkdf2-sha512$10000$$")]
    public void Un_hash_mal_formado_nunca_verifica(string hash)
    {
        Assert.Equal(ResultadoVerificacionContrasena.Incorrecta, Crear().Verificar(hash, "Contrasena#Segura1"));
    }

    [Fact]
    public void Sin_hash_devuelve_incorrecta()
    {
        Assert.Equal(ResultadoVerificacionContrasena.Incorrecta, Crear().Verificar(null, "lo-que-sea"));
    }

    [Fact]
    public void Las_iteraciones_por_defecto_cumplen_la_recomendacion_actual()
    {
        Assert.True(new OpcionesHash().Iteraciones >= 210_000);
    }
}
