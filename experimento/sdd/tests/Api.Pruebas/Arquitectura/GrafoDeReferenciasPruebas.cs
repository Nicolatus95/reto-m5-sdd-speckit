using System.Xml.Linq;

namespace Api.Pruebas.Arquitectura;

public class GrafoDeReferenciasPruebas
{
    private static readonly Dictionary<string, string[]> Permitidas = new()
    {
        ["Dominio"] = [],
        ["Aplicacion"] = ["Dominio"],
        ["Infraestructura"] = ["Aplicacion", "Dominio"],
        ["Api"] = ["Aplicacion", "Infraestructura"],
    };

    [Theory]
    [InlineData("Dominio")]
    [InlineData("Aplicacion")]
    [InlineData("Infraestructura")]
    [InlineData("Api")]
    public void Las_referencias_de_proyecto_son_exactamente_las_permitidas(string proyecto)
    {
        var referencias = LeerReferencias(proyecto);

        Assert.Equal(Permitidas[proyecto].Order(), referencias.Order());
    }

    [Fact]
    public void El_dominio_no_referencia_paquetes_de_infraestructura()
    {
        var paquetes = LeerPaquetes("Dominio");

        Assert.Empty(paquetes);
    }

    [Fact]
    public void La_aplicacion_no_referencia_entity_framework_ni_aspnetcore()
    {
        var paquetes = LeerPaquetes("Aplicacion");

        Assert.DoesNotContain(paquetes, p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(paquetes, p => p.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    private static string[] LeerReferencias(string proyecto) =>
        XDocument.Load(RutaCsproj(proyecto))
            .Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string)e.Attribute("Include")!).Replace('\\', '/')))
            .ToArray();

    private static string[] LeerPaquetes(string proyecto) =>
        XDocument.Load(RutaCsproj(proyecto))
            .Descendants("PackageReference")
            .Select(e => (string)e.Attribute("Include")!)
            .ToArray();

    private static string RutaCsproj(string proyecto)
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio is not null)
        {
            var candidato = Path.Combine(directorio.FullName, "src", proyecto, $"{proyecto}.csproj");
            if (File.Exists(candidato))
            {
                return candidato;
            }

            directorio = directorio.Parent;
        }

        throw new FileNotFoundException($"No se encontró el proyecto {proyecto}.");
    }
}
