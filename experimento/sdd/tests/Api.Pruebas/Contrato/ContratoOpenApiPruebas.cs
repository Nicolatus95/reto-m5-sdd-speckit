using System.Text.RegularExpressions;
using Api.Pruebas.Apoyo;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Pruebas.Contrato;

/// <summary>Los endpoints /api de la aplicación y el contrato OpenAPI deben coincidir en ambos sentidos.</summary>
public class ContratoOpenApiPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    private static string NormalizarRuta(string ruta) => Regex.Replace(ruta, @"\{(\w+)(:[^}]*)?\}", "{$1}");

    private HashSet<(string Ruta, string Metodo)> EndpointsDeLaAplicacion()
    {
        _ = fabrica.CreateClient();
        var endpoints = fabrica.Services.GetServices<EndpointDataSource>().SelectMany(f => f.Endpoints).OfType<RouteEndpoint>();
        return endpoints
            .Where(e => e.RoutePattern.RawText is { } texto && texto.StartsWith("api/", StringComparison.Ordinal))
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []).Select(m => ("/" + NormalizarRuta(e.RoutePattern.RawText!), m)))
            .ToHashSet();
    }

    [Fact]
    public void Todo_endpoint_api_esta_en_el_contrato()
    {
        var contrato = LectorContrato.Leer().Select(o => (o.Ruta, o.Metodo)).ToHashSet();

        var sobrantes = EndpointsDeLaAplicacion().Except(contrato).Select(e => $"{e.Metodo} {e.Ruta}").Order().ToList();

        Assert.Empty(sobrantes);
    }

    [Fact]
    public void Toda_operacion_del_contrato_existe_en_la_aplicacion()
    {
        var aplicacion = EndpointsDeLaAplicacion();

        var faltantes = LectorContrato.Leer()
            .Select(o => (o.Ruta, o.Metodo))
            .Where(o => !aplicacion.Contains(o))
            .Select(o => $"{o.Metodo} {o.Ruta}")
            .Order()
            .ToList();

        Assert.Empty(faltantes);
    }

    [Fact]
    public void El_contrato_declara_quince_operaciones_y_cada_una_exige_sesion_o_una_opcion_salvo_el_inicio()
    {
        var operaciones = LectorContrato.Leer();

        Assert.Equal(15, operaciones.Count);
        Assert.All(
            operaciones.Where(o => o.Ruta != "/api/autenticacion/iniciar-sesion"),
            o => Assert.True(o.SoloSesion ^ o.OpcionMenu is not null, $"{o.Metodo} {o.Ruta} debe declarar solo una de las dos extensiones."));
    }
}
