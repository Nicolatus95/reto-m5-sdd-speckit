using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Reglas;
using Seguridad.Infraestructura.Persistencia;

namespace Seguridad.Api.Pruebas;

public class AutenticacionPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    private HttpClient Anonimo => fabrica.CreateClient();

    private Task<HttpResponseMessage> Login(string usuario, string contrasena) =>
        Anonimo.PostAsJsonAsync("/api/autenticacion/inicio-sesion", new { nombreUsuario = usuario, contrasena });

    [Fact]
    public async Task Inicio_de_sesion_correcto_devuelve_un_token_bearer_e_identifica_al_usuario()
    {
        await fabrica.ClienteAdministradorAsync();

        var respuesta = await Login("admin", FabricaApi.ContrasenaFinalAdmin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.LeerJsonAsync();
        Assert.Equal("Bearer", json.GetProperty("tipoToken").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("token").GetString()));
        Assert.Equal("admin", json.GetProperty("usuario").GetProperty("nombreUsuario").GetString());
        Assert.False(json.GetProperty("requiereCambioContrasena").GetBoolean());
        Assert.DoesNotContain("hash", await respuesta.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task El_primer_inicio_del_administrador_exige_cambiar_la_contrasena()
    {
        using var otraFabrica = new FabricaApi();

        var respuesta = await otraFabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/inicio-sesion",
            new { nombreUsuario = "admin", contrasena = FabricaApi.ContrasenaInicialAdmin });

        var json = await respuesta.LeerJsonAsync();
        Assert.True(json.GetProperty("requiereCambioContrasena").GetBoolean());
        var token = json.GetProperty("token").GetString()!;
        var cliente = otraFabrica.ClienteConToken(token);
        Assert.Empty((await cliente.GetFromJsonAsync<string[]>("/api/menu"))!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Usuario_inexistente_y_contrasena_incorrecta_son_indistinguibles()
    {
        await fabrica.ClienteAdministradorAsync();

        var inexistente = await Login("fantasma", "Cualquier#Clave123");
        var incorrecta = await Login("admin", "Incorrecta#Clave123");

        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, incorrecta.StatusCode);
        Assert.Equal(await inexistente.Content.ReadAsStringAsync(), await incorrecta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Se_bloquea_la_cuenta_tras_cinco_intentos_fallidos()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(usuario.NombreUsuario, "Mala#Clave12345")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(usuario.NombreUsuario, usuario.Contrasena)).StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"nombreUsuario":"","contrasena":""}""")]
    [InlineData("""{"nombreUsuario":"admin"}""")]
    [InlineData("no es json")]
    public async Task Las_solicitudes_mal_formadas_dan_400(string cuerpo)
    {
        var respuesta = await Anonimo.PostAsync(
            "/api/autenticacion/inicio-sesion",
            new StringContent(cuerpo, new MediaTypeHeaderValue("application/json")));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_inicio_de_sesion_no_es_vulnerable_a_inyeccion_en_el_usuario()
    {
        var respuesta = await Login("' OR '1'='1' --", "x");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/api/menu")]
    [InlineData("/api/usuarios")]
    [InlineData("/api/roles")]
    public async Task Sin_token_los_recursos_responden_401(string ruta)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anonimo.GetAsync(ruta)).StatusCode);
    }

    [Theory]
    [InlineData("basura")]
    [InlineData("eyJhbGciOiJub25lIn0.eyJzdWIiOiIxIn0.")]
    public async Task Un_token_invalido_responde_401(string token)
    {
        var cliente = Anonimo;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Un_token_bien_firmado_sin_sesion_registrada_responde_401()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        using var alcance = fabrica.Services.CreateScope();
        var emisor = alcance.ServiceProvider.GetRequiredService<IEmisorTokens>();
        var usuario = Usuario.Crear("falso", "Falso", "h", DateTimeOffset.UtcNow);
        var sesionNoPersistida = Sesion.Iniciar(usuario.Id, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
        var token = emisor.Emitir(sesionNoPersistida, usuario).Token;

        Assert.NotNull(admin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fabrica.ClienteConToken(token).GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Cerrar_sesion_invalida_el_token_pero_no_los_de_otras_sesiones()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");
        var otroToken = await fabrica.ObtenerTokenAsync(usuario.NombreUsuario, usuario.Contrasena);

        var cierre = await usuario.Cliente.PostAsync("/api/autenticacion/cierre-sesion", null);

        Assert.Equal(HttpStatusCode.NoContent, cierre.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Cliente.GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await fabrica.ClienteConToken(otroToken).GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_revoca_las_otras_sesiones_y_la_anterior_deja_de_servir()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");
        var otroToken = await fabrica.ObtenerTokenAsync(usuario.NombreUsuario, usuario.Contrasena);
        const string nueva = "Nueva#Clave987654";

        var cambio = await usuario.Cliente.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = usuario.Contrasena, contrasenaNueva = nueva });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fabrica.ClienteConToken(otroToken).GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await usuario.Cliente.GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(usuario.NombreUsuario, usuario.Contrasena)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(usuario.NombreUsuario, nueva)).StatusCode);
    }

    [Fact]
    public async Task El_cambio_de_contrasena_exige_la_actual_y_cumplir_la_politica()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");

        var actualIncorrecta = await usuario.Cliente.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = "Incorrecta#Clave1", contrasenaNueva = "Nueva#Clave987654" });
        var debil = await usuario.Cliente.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = usuario.Contrasena, contrasenaNueva = "debil" });

        Assert.Equal(HttpStatusCode.BadRequest, actualIncorrecta.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, debil.StatusCode);
        Assert.True((await debil.LeerJsonAsync()).GetProperty("errores").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Con_la_contrasena_caducada_solo_se_puede_cambiarla_y_no_se_puede_reutilizar_una_anterior()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");
        Assert.Single((await usuario.Cliente.GetFromJsonAsync<string[]>("/api/menu"))!);

        await EnvejecerContrasenaAsync(usuario.Id);

        Assert.Empty((await usuario.Cliente.GetFromJsonAsync<string[]>("/api/menu"))!);
        var inicio = await (await Login(usuario.NombreUsuario, usuario.Contrasena)).LeerJsonAsync();
        Assert.True(inicio.GetProperty("requiereCambioContrasena").GetBoolean());
        var cliente = fabrica.ClienteConToken(inicio.GetProperty("token").GetString()!);
        Assert.Empty((await cliente.GetFromJsonAsync<string[]>("/api/menu"))!);

        var reutilizada = await cliente.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = usuario.Contrasena, contrasenaNueva = "Temporal#Clave123" });
        Assert.Equal(HttpStatusCode.BadRequest, reutilizada.StatusCode);

        var cambio = await cliente.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = usuario.Contrasena, contrasenaNueva = "Renovada#Clave2026" });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Single((await cliente.GetFromJsonAsync<string[]>("/api/menu"))!);
        var nuevoInicio = await (await Login(usuario.NombreUsuario, "Renovada#Clave2026")).LeerJsonAsync();
        Assert.False(nuevoInicio.GetProperty("requiereCambioContrasena").GetBoolean());
    }

    private async Task EnvejecerContrasenaAsync(Guid usuarioId)
    {
        using var alcance = fabrica.Services.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoSeguridad>();
        var usuario = await contexto.Usuarios.SingleAsync(u => u.Id == usuarioId);
        contexto.Entry(usuario).Property(u => u.ContrasenaCambiadaEn).CurrentValue =
            DateTimeOffset.UtcNow - PoliticaDeVigenciaDeContrasena.Vigencia - TimeSpan.FromDays(1);
        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task Cambiar_la_contrasena_sin_sesion_responde_401()
    {
        var respuesta = await Anonimo.PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = "a", contrasenaNueva = "b" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}

public class LimiteDeInicioDeSesionPruebas
{
    [Fact]
    public async Task Excedido_el_limite_por_minuto_responde_429()
    {
        using var fabrica = new FabricaApi { LimiteInicioSesion = 3 };
        var cliente = fabrica.CreateClient();

        var estados = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            var respuesta = await cliente.PostAsJsonAsync(
                "/api/autenticacion/inicio-sesion",
                new { nombreUsuario = "alguien", contrasena = "Cualquier#Clave123" });
            estados.Add(respuesta.StatusCode);
        }

        Assert.Equal(3, estados.Count(e => e == HttpStatusCode.Unauthorized));
        Assert.Equal(2, estados.Count(e => e == HttpStatusCode.TooManyRequests));
    }
}
