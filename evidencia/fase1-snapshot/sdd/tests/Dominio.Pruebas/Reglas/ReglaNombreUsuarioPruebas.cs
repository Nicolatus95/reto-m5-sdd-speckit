using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class ReglaNombreUsuarioPruebas
{
    [Theory]
    [InlineData("ab", false)]
    [InlineData("abc", true)]
    [InlineData("a.b_c-d9", true)]
    [InlineData("con espacio", false)]
    [InlineData("acentó", false)]
    [InlineData("usuario@correo", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Valida_formato(string? nombre, bool esperado) =>
        Assert.Equal(esperado, ReglaNombreUsuario.EsValido(nombre));

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Valida_longitud_maxima(int longitud, bool esperado) =>
        Assert.Equal(esperado, ReglaNombreUsuario.EsValido(new string('a', longitud)));

    [Fact]
    public void Normaliza_sin_distinguir_mayusculas() =>
        Assert.Equal(ReglaNombreUsuario.Normalizar("Admin"), ReglaNombreUsuario.Normalizar("aDMIN"));
}
