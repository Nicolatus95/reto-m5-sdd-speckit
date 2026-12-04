using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;

namespace Api.Pruebas.Autenticacion;

/// <summary>US7: vigencia de la contraseña. Con la contraseña caducada el acceso se acepta, pero la sesión queda limitada.</summary>
public class VigenciaContrasenaPruebas
{
    private const string RutaInicio = "/api/autenticacion/iniciar-sesion";
    private const string RutaCambio = "/api/autenticacion/cambiar-contrasena";
    private const string Nueva = "Nuevo9!kQm2#Zp7";

    private static DateTime Antigua(FabricaApi fabrica, int dias = 91) => fabrica.Reloj.GetUtcNow().UtcDateTime.AddDays(-dias);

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
        fabrica.CreateClient().PostAsJsonAsync(RutaInicio, new { nombreUsuario = usuario, contrasena });

    private static async Task<string> CodigoAsync(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString()!;

    [Fact]
    public async Task Escenario_1_el_inicio_de_sesion_con_la_contrasena_caducada_da_200_y_marca_la_caducidad()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("caducado", contrasenaCambiadaUtc: Antigua(fabrica));

        var respuesta = await Entrar(fabrica, "caducado", DatosPrueba.ContrasenaPorDefecto);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var usuario = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");
        Assert.True(usuario.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.True(usuario.GetProperty("contrasenaCaducada").GetBoolean());
    }

    [Fact]
    public async Task En_el_limite_exacto_de_la_vigencia_la_contrasena_no_esta_caducada()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("limite", contrasenaCambiadaUtc: Antigua(fabrica, 90));

        var usuario = (await (await Entrar(fabrica, "limite", DatosPrueba.ContrasenaPorDefecto))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");

        Assert.False(usuario.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.False(usuario.GetProperty("contrasenaCaducada").GetBoolean());
    }

    [Fact]
    public async Task Escenario_2_menu_y_operaciones_con_opcion_responden_403_contrasena_caducada()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var rol = await datos.CrearRolAsync("Seguridad", OpcionesMenu.SeguridadUsuarios);
        var id = await datos.CrearUsuarioAsync("caducado", rolesIds: [rol.Id]);
        await datos.FecharContrasenaAsync(id, Antigua(fabrica));
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var menu = await cliente.GetAsync("/api/menu");
        var usuarios = await cliente.GetAsync("/api/usuarios");

        Assert.Equal(HttpStatusCode.Forbidden, menu.StatusCode);
        Assert.Equal("contrasena_caducada", await CodigoAsync(menu));
        Assert.Equal(HttpStatusCode.Forbidden, usuarios.StatusCode);
        Assert.Equal("contrasena_caducada", await CodigoAsync(usuarios));
    }

    [Fact]
    public async Task Con_solo_el_indicador_de_cambio_pendiente_el_codigo_sigue_siendo_cambio_contrasena_requerido()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("temporal", debeCambiarContrasena: true);
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var menu = await cliente.GetAsync("/api/menu");

        Assert.Equal(HttpStatusCode.Forbidden, menu.StatusCode);
        Assert.Equal("cambio_contrasena_requerido", await CodigoAsync(menu));
        var usuario = (await (await Entrar(fabrica, "temporal", DatosPrueba.ContrasenaPorDefecto))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");
        Assert.True(usuario.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.False(usuario.GetProperty("contrasenaCaducada").GetBoolean());
    }

    [Fact]
    public async Task Con_ambas_causas_responde_contrasena_caducada_y_un_unico_cambio_las_resuelve()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("ambas", debeCambiarContrasena: true, contrasenaCambiadaUtc: Antigua(fabrica, 120));
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var antes = await cliente.GetAsync("/api/menu");
        var cambio = await cliente.PostAsJsonAsync(
            RutaCambio, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = Nueva });

        Assert.Equal("contrasena_caducada", await CodigoAsync(antes));
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Escenario_3_cerrar_sesion_y_cambiar_contrasena_funcionan_y_tras_cambiarla_el_mismo_token_usa_el_menu()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("caducado", contrasenaCambiadaUtc: Antigua(fabrica));
        var token = (await (await Entrar(fabrica, "caducado", DatosPrueba.ContrasenaPorDefecto))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        var cliente = ClienteCon(fabrica, token);

        var cambio = await cliente.PostAsJsonAsync(
            RutaCambio, new { contrasenaActual = DatosPrueba.ContrasenaPorDefecto, contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/menu")).StatusCode);
        var siguiente = (await (await Entrar(fabrica, "caducado", Nueva)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");
        Assert.False(siguiente.GetProperty("contrasenaCaducada").GetBoolean());
        Assert.False(siguiente.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync("/api/autenticacion/cerrar-sesion", null)).StatusCode);
    }

    [Fact]
    public async Task Una_sesion_caduca_tambien_si_la_contrasena_vence_con_la_sesion_abierta()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("por.caducar", contrasenaCambiadaUtc: Antigua(fabrica, 90).AddMinutes(10));
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);

        var antes = await cliente.GetAsync("/api/menu");
        fabrica.Reloj.Advance(TimeSpan.FromMinutes(20));
        var despues = await cliente.GetAsync("/api/menu");

        Assert.Equal(HttpStatusCode.OK, antes.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, despues.StatusCode);
        Assert.Equal("contrasena_caducada", await CodigoAsync(despues));
    }

    [Fact]
    public async Task Escenario_4_el_unico_administrador_con_la_contrasena_caducada_puede_cambiarla_y_operar()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var admin = await datos.CrearSesionDeAdministradorAsync();
        await datos.FecharContrasenaAsync(admin.UsuarioId, Antigua(fabrica));
        var cliente = ClienteCon(fabrica, admin.Token);

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/usuarios")).StatusCode);
        var cambio = await cliente.PostAsJsonAsync(
            RutaCambio, new { contrasenaActual = FabricaApi.ContrasenaAdministrador, contrasenaNueva = Nueva });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Un_usuario_reactivado_con_la_contrasena_caducada_debe_cambiarla()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var admin = ClienteCon(fabrica, (await datos.CrearSesionDeAdministradorAsync()).Token);
        var id = await datos.CrearUsuarioAsync("reactivado", activo: false, contrasenaCambiadaUtc: Antigua(fabrica, 200));

        var reactivar = await admin.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Reactivado", activo = true });
        var entrada = await Entrar(fabrica, "reactivado", DatosPrueba.ContrasenaPorDefecto);

        Assert.Equal(HttpStatusCode.OK, reactivar.StatusCode);
        Assert.Equal(HttpStatusCode.OK, entrada.StatusCode);
        var usuario = (await entrada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");
        Assert.True(usuario.GetProperty("contrasenaCaducada").GetBoolean());
    }

    [Fact]
    public async Task Escenario_8_un_inicio_de_sesion_fallido_no_revela_la_caducidad()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("caducado", contrasenaCambiadaUtc: Antigua(fabrica, 200));
        await datos.CrearUsuarioAsync("vigente");

        var sobreCaducado = await Entrar(fabrica, "caducado", "incorrecta-1");
        var sobreVigente = await Entrar(fabrica, "vigente", "incorrecta-1");

        Assert.Equal(HttpStatusCode.Unauthorized, sobreCaducado.StatusCode);
        Assert.Equal(await sobreVigente.Content.ReadAsStringAsync(), await sobreCaducado.Content.ReadAsStringAsync());
        Assert.DoesNotContain("caduc", await sobreCaducado.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }
}
