using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Pruebas;

public class ReglasDeNombreUsuarioPruebas
{
    [Theory]
    [InlineData("  Maria.Lopez ", "maria.lopez")]
    [InlineData("ADMIN", "admin")]
    [InlineData("a-b_c.1", "a-b_c.1")]
    public void Normaliza_a_minusculas_y_sin_espacios(string entrada, string esperado)
    {
        Assert.Equal(esperado, ReglasDeNombreUsuario.Normalizar(entrada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("con espacio")]
    [InlineData("acentuadó")]
    [InlineData("a@b.com")]
    [InlineData("x' OR 1=1 --")]
    public void Rechaza_nombres_invalidos(string? entrada)
    {
        Assert.Throws<ExcepcionDeValidacion>(() => ReglasDeNombreUsuario.Normalizar(entrada));
    }

    [Fact]
    public void Rechaza_nombres_demasiado_largos()
    {
        Assert.Throws<ExcepcionDeValidacion>(() => ReglasDeNombreUsuario.Normalizar(new string('a', 51)));
    }
}
