using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Seguridad;

public class ErroresYCorsPruebas : IClassFixture<FabricaApi>
{
    private const string Origen = FabricaApi.OrigenPermitido;

    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public ErroresYCorsPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private async Task<HttpClient> ClienteAdministradorAsync()
    {
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await _datos.CrearSesionDeAdministradorAsync()).Token);
        return cliente;
    }

    private static StringContent Json(string texto) => new(texto, Encoding.UTF8, "application/json");

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"nombreUsuario\":")]
    [InlineData("[1,2,3]")]
    [InlineData("{\"nombreUsuario\":123,\"nombreCompleto\":true,\"contrasenaInicial\":[],\"rolesIds\":\"x\"}")]
    [InlineData("{\"nombreUsuario\":\"a.b\",\"nombreCompleto\":\"X\",\"contrasenaInicial\":\"Zx9!kQm2#Lp7\",\"rolesIds\":[\"no-es-guid\"]}")]
    public async Task Un_alta_con_cuerpo_vacio_incompleto_mal_formado_o_de_tipo_incorrecto_responde_400_sin_cambios(string cuerpo)
    {
        var cliente = await ClienteAdministradorAsync();
        var antes = await _datos.EjecutarAsync(db => db.Usuarios.CountAsync());

        var respuesta = await cliente.PostAsync("/api/usuarios", Json(cuerpo));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validacion", problema.GetProperty("codigo").GetString());
        Assert.True(problema.TryGetProperty("errores", out _));
        var texto = problema.GetRawText();
        Assert.DoesNotContain("System.", texto, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", texto, StringComparison.Ordinal);
        Assert.Equal(antes, await _datos.EjecutarAsync(db => db.Usuarios.CountAsync()));
    }

    [Fact]
    public async Task Un_alta_incompleta_indica_los_campos_que_faltan()
    {
        var cliente = await ClienteAdministradorAsync();

        var respuesta = await cliente.PostAsync("/api/usuarios", Json("{}"));

        var errores = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores");
        Assert.True(errores.TryGetProperty("nombreUsuario", out _));
        Assert.True(errores.TryGetProperty("contrasenaInicial", out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"nombreUsuario\":5,\"contrasena\":{}}")]
    public async Task El_inicio_de_sesion_con_cuerpos_invalidos_responde_400_validacion(string cuerpo)
    {
        var respuesta = await _fabrica.CreateClient().PostAsync("/api/autenticacion/iniciar-sesion", Json(cuerpo));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("validacion", (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task El_error_no_controlado_responde_500_generico_sin_trazas_ni_detalles()
    {
        var respuesta = await _fabrica.CreateClient().GetAsync("/pruebas/error");

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("error_interno", texto, StringComparison.Ordinal);
        Assert.DoesNotContain("secreto", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Usuarios", texto, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", texto, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", texto, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Con_un_origen_autorizado_hay_cabeceras_cors_y_con_otro_no()
    {
        var autorizado = new HttpRequestMessage(HttpMethod.Get, "/pruebas/anonimo");
        autorizado.Headers.Add("Origin", Origen);
        var ajeno = new HttpRequestMessage(HttpMethod.Get, "/pruebas/anonimo");
        ajeno.Headers.Add("Origin", "https://malicioso.ejemplo.test");

        var conOrigen = await _fabrica.CreateClient().SendAsync(autorizado);
        var conOtro = await _fabrica.CreateClient().SendAsync(ajeno);

        Assert.Equal(Origen, conOrigen.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(conOtro.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task La_verificacion_previa_permite_authorization_y_content_type_solo_al_origen_autorizado()
    {
        HttpRequestMessage Previa(string origen)
        {
            var peticion = new HttpRequestMessage(HttpMethod.Options, "/api/usuarios");
            peticion.Headers.Add("Origin", origen);
            peticion.Headers.Add("Access-Control-Request-Method", "POST");
            peticion.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
            return peticion;
        }

        var permitida = await _fabrica.CreateClient().SendAsync(Previa(Origen));
        var rechazada = await _fabrica.CreateClient().SendAsync(Previa("https://malicioso.ejemplo.test"));

        Assert.True(permitida.IsSuccessStatusCode);
        var cabeceras = string.Join(',', permitida.Headers.GetValues("Access-Control-Allow-Headers")).ToLowerInvariant();
        Assert.Contains("authorization", cabeceras, StringComparison.Ordinal);
        Assert.Contains("content-type", cabeceras, StringComparison.Ordinal);
        Assert.False(rechazada.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
