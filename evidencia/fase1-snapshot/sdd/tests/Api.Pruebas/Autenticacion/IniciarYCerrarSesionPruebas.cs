using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Entidades;

namespace Api.Pruebas.Autenticacion;

public class IniciarYCerrarSesionPruebas : IClassFixture<FabricaApi>
{
    private const string RutaIniciar = "/api/autenticacion/iniciar-sesion";
    private const string RutaCerrar = "/api/autenticacion/cerrar-sesion";

    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public IniciarYCerrarSesionPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private Task<HttpResponseMessage> Iniciar(string? usuario, string? contrasena) =>
        _fabrica.CreateClient().PostAsJsonAsync(RutaIniciar, new { nombreUsuario = usuario, contrasena });

    private async Task<HttpClient> ClienteAutenticadoAsync(string usuario, string contrasena)
    {
        var respuesta = await Iniciar(usuario, contrasena);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", cuerpo.GetProperty("token").GetString());
        return cliente;
    }

    [Fact]
    public async Task Escenario_1_el_administrador_inicia_sesion_y_recibe_token_y_datos_basicos()
    {
        var respuesta = await Iniciar("admin", FabricaApi.ContrasenaAdministrador);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("no-store", respuesta.Headers.CacheControl?.ToString());
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(cuerpo.GetProperty("token").GetString()));
        Assert.Equal("Bearer", cuerpo.GetProperty("tipoToken").GetString());
        Assert.Equal(30, cuerpo.GetProperty("inactividadMinutos").GetInt32());
        Assert.True(cuerpo.TryGetProperty("expiraAbsolutaUtc", out _));
        var usuario = cuerpo.GetProperty("usuario");
        Assert.Equal("admin", usuario.GetProperty("nombreUsuario").GetString());
        Assert.True(usuario.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.False(cuerpo.GetRawText().Contains("hash", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Escenario_2_tras_cerrar_sesion_el_token_se_rechaza()
    {
        var cliente = await ClienteAutenticadoAsync("admin", FabricaApi.ContrasenaAdministrador);

        var cierre = await cliente.PostAsync(RutaCerrar, null);
        var reuso = await cliente.PostAsync(RutaCerrar, null);

        Assert.Equal(HttpStatusCode.NoContent, cierre.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);
        Assert.Contains(
            await _datos.LeerEventosAsync(),
            e => e.Accion == AccionSeguridad.CierreSesion && e.Resultado == ResultadoSeguridad.Exitoso);
    }

    [Fact]
    public async Task Escenarios_3_y_4_los_tres_fallos_tienen_estado_y_cuerpo_identicos()
    {
        await _datos.CrearUsuarioAsync("existente");
        await _datos.CrearUsuarioAsync("desactivado", activo: false);

        var respuestas = new[]
        {
            await Iniciar("no.existe", DatosPrueba.ContrasenaPorDefecto),
            await Iniciar("existente", "contraseña-equivocada-1"),
            await Iniciar("desactivado", DatosPrueba.ContrasenaPorDefecto),
        };
        var cuerpos = new List<string>();
        foreach (var respuesta in respuestas)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
            cuerpos.Add(await respuesta.Content.ReadAsStringAsync());
        }

        Assert.All(cuerpos, c => Assert.Equal(cuerpos[0], c));
        Assert.Contains("credenciales_invalidas", cuerpos[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Escenario_5_la_sesion_vence_por_inactividad()
    {
        var sesion = await _datos.CrearUsuarioConOpcionesAsync("inactivo");
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/sesion-cualquiera")).StatusCode);

        _fabrica.Reloj.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/pruebas/sesion-cualquiera")).StatusCode);
    }

    [Fact]
    public async Task Cinco_fallos_bloquean_la_cuenta_y_el_rechazo_sigue_siendo_generico()
    {
        await _datos.CrearUsuarioAsync("bloqueable");
        for (var i = 0; i < 5; i++)
        {
            await Iniciar("bloqueable", "contraseña-equivocada-1");
        }

        var correcta = await Iniciar("bloqueable", DatosPrueba.ContrasenaPorDefecto);

        Assert.Equal(HttpStatusCode.Unauthorized, correcta.StatusCode);
        Assert.Contains("credenciales_invalidas", await correcta.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains(await _datos.LeerEventosAsync(), e => e.Accion == AccionSeguridad.Bloqueo);
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("admin", null)]
    public async Task Los_datos_vacios_responden_400_validacion(string? usuario, string? contrasena)
    {
        var respuesta = await Iniciar(usuario, contrasena);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validacion", cuerpo.GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Cerrar_sesion_sin_token_responde_401()
    {
        var respuesta = await _fabrica.CreateClient().PostAsync(RutaCerrar, null);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
