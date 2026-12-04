using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;

namespace Api.Pruebas.Autenticacion;

public class CambiarContrasenaPruebas
{
    private const string Ruta = "/api/autenticacion/cambiar-contrasena";
    private const string Nueva = "Nuevo9!kQm2#Zp7";

    private static HttpClient ClienteCon(FabricaApi fabrica, string? token)
    {
        var cliente = fabrica.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    private static Task<HttpResponseMessage> Entrar(FabricaApi fabrica, string usuario, string contrasena) =>
        fabrica.CreateClient().PostAsJsonAsync("/api/autenticacion/iniciar-sesion", new { nombreUsuario = usuario, contrasena });

    private static async Task<string> TokenAsync(FabricaApi fabrica, string usuario, string contrasena) =>
        (await (await Entrar(fabrica, usuario, contrasena)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

    [Fact]
    public async Task Escenario_1_el_cambio_correcto_responde_204_y_la_contrasena_anterior_deja_de_funcionar()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("cambiante");
        var cliente = ClienteCon(fabrica, await TokenAsync(fabrica, "cambiante", DatosPrueba.ContrasenaPorDefecto));

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Entrar(fabrica, "cambiante", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Entrar(fabrica, "cambiante", Nueva)).StatusCode);
    }

    [Fact]
    public async Task Escenario_2_una_actual_incorrecta_responde_400_validacion_sin_modificar_la_contrasena()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("equivocado");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = "no-es-esta-1", contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validacion", problema.GetProperty("codigo").GetString());
        Assert.True(problema.GetProperty("errores").TryGetProperty("contrasenaActual", out _));
        Assert.DoesNotContain(Nueva, problema.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await Entrar(fabrica, "equivocado", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
    }

    [Theory]
    [InlineData("corta1!A")]
    [InlineData("sinmayusculas9!zzzz")]
    [InlineData("Zx9!kQm2#Lp7")]
    public async Task Escenario_3_una_nueva_que_incumple_la_politica_o_es_igual_a_la_actual_responde_400_con_la_regla(string nueva)
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("exigente");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = nueva });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var errores = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores");
        Assert.True(errores.TryGetProperty("contrasenaNueva", out var reglas));
        Assert.True(reglas.GetArrayLength() >= 1);
        Assert.False(errores.TryGetProperty("contrasenaActual", out _));
    }

    [Fact]
    public async Task Escenario_4_el_administrador_inicial_solo_puede_cambiar_la_contrasena_o_cerrar_sesion_hasta_cambiarla()
    {
        using var fabrica = new FabricaApi();
        var cliente = ClienteCon(fabrica, await TokenAsync(fabrica, "admin", FabricaApi.ContrasenaAdministrador));

        var menu = await cliente.GetAsync("/api/menu");
        var usuarios = await cliente.GetAsync("/api/usuarios");

        Assert.Equal(HttpStatusCode.Forbidden, menu.StatusCode);
        Assert.Equal("cambio_contrasena_requerido", (await menu.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, usuarios.StatusCode);

        var cambio = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = FabricaApi.ContrasenaAdministrador, contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/usuarios")).StatusCode);
        var otra = ClienteCon(fabrica, await TokenAsync(fabrica, "admin", Nueva));
        Assert.Equal(HttpStatusCode.NoContent, (await otra.PostAsync("/api/autenticacion/cerrar-sesion", null)).StatusCode);
    }

    [Fact]
    public async Task Escenario_5_las_demas_sesiones_se_cierran_y_la_actual_sigue_valida()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var rol = await datos.CrearRolAsync("Reportes", OpcionesMenu.Reportes);
        var id = await datos.CrearUsuarioAsync("multisesion", rolesIds: [rol.Id]);
        var actual = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var otra = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        await actual.PostAsJsonAsync(Ruta, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.OK, (await actual.GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otra.GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Cinco_actuales_incorrectas_bloquean_el_inicio_de_sesion_con_el_mismo_401_generico()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("adivinado");
        var sesion = await datos.CrearSesionAsync(id);
        var cliente = ClienteCon(fabrica, sesion.Token);
        var referencia = await (await Entrar(fabrica, "no.existe", "incorrecta-1")).Content.ReadAsStringAsync();

        for (var i = 0; i < 5; i++)
        {
            await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = "incorrecta-1", contrasenaNueva = Nueva });
        }

        var bloqueado = await Entrar(fabrica, "adivinado", DatosPrueba.ContrasenaPorDefecto);
        Assert.Equal(HttpStatusCode.Unauthorized, bloqueado.StatusCode);
        Assert.Equal(referencia, await bloqueado.Content.ReadAsStringAsync());
        var conCorrecta = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = Nueva });
        Assert.Equal(HttpStatusCode.BadRequest, conCorrecta.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Sin_sesion_responde_401_y_un_cuerpo_incompleto_responde_400()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("incompleto");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var sinSesion = await ClienteCon(fabrica, null).PostAsJsonAsync(Ruta, new { contrasenaActual = "x", contrasenaNueva = "y" });
        var incompleto = await cliente.PostAsJsonAsync(Ruta, new { contrasenaActual = "x" });

        Assert.Equal(HttpStatusCode.Unauthorized, sinSesion.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, incompleto.StatusCode);
    }
}
