using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Autenticacion;

/// <summary>US7 escenarios 5 a 7: una contraseña no puede repetir ninguna de las 5 más recientes.</summary>
public class HistorialContrasenaPruebas
{
    private const string RutaCambio = "/api/autenticacion/cambiar-contrasena";

    private static string Contrasena(int numero) => $"Nuevo{numero}9!kQm2#Zp7";

    private static HttpClient ClienteCon(FabricaApi fabrica, string token)
    {
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    /// <summary>Cambia la contraseña 5 veces avanzando el reloj entre cambios; deja la 5 como actual y la 1 a 4 en el historial.</summary>
    private static async Task<string> CambiarCincoVecesAsync(FabricaApi fabrica, HttpClient cliente)
    {
        var actual = DatosPrueba.ContrasenaPorDefecto;
        for (var numero = 1; numero <= 5; numero++)
        {
            fabrica.Reloj.Advance(TimeSpan.FromMinutes(1));
            var respuesta = await cliente.PostAsJsonAsync(RutaCambio, new { contrasenaActual = actual, contrasenaNueva = Contrasena(numero) });
            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
            actual = Contrasena(numero);
        }

        return actual;
    }

    [Fact]
    public async Task Escenario_5_una_contrasena_reciente_responde_400_en_contrasena_nueva_y_una_fuera_del_conjunto_se_acepta()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("historico");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var actual = await CambiarCincoVecesAsync(fabrica, cliente);

        foreach (var reciente in new[] { 5, 4, 3, 2, 1 })
        {
            var respuesta = await cliente.PostAsJsonAsync(RutaCambio, new { contrasenaActual = actual, contrasenaNueva = Contrasena(reciente) });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("validacion", problema.GetProperty("codigo").GetString());
            Assert.True(problema.GetProperty("errores").TryGetProperty("contrasenaNueva", out _));
            Assert.DoesNotContain(Contrasena(reciente), problema.GetRawText(), StringComparison.Ordinal);
        }

        var fuera = await cliente.PostAsJsonAsync(
            RutaCambio, new { contrasenaActual = actual, contrasenaNueva = DatosPrueba.ContrasenaPorDefecto });
        Assert.Equal(HttpStatusCode.NoContent, fuera.StatusCode);
    }

    [Fact]
    public async Task Escenario_6_los_rechazos_repetidos_por_reutilizacion_no_bloquean_la_cuenta()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("insistente");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var actual = await CambiarCincoVecesAsync(fabrica, cliente);

        for (var i = 0; i < 8; i++)
        {
            var respuesta = await cliente.PostAsJsonAsync(RutaCambio, new { contrasenaActual = actual, contrasenaNueva = Contrasena(3) });
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        var entrada = await fabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = "insistente", contrasena = actual });
        Assert.Equal(HttpStatusCode.OK, entrada.StatusCode);
        Assert.Equal(0, await datos.EjecutarAsync(db => db.Usuarios.Where(u => u.Id == id).Select(u => u.IntentosFallidos).SingleAsync()));
    }

    [Fact]
    public async Task Escenario_7_el_restablecimiento_rechaza_una_temporal_reciente_con_400_en_contrasena_temporal()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var admin = ClienteCon(fabrica, (await datos.CrearSesionDeAdministradorAsync()).Token);
        var id = await datos.CrearUsuarioAsync("restablecido");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        await CambiarCincoVecesAsync(fabrica, cliente);

        var respuesta = await admin.PostAsJsonAsync($"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = Contrasena(2) });
        var aceptada = await admin.PostAsJsonAsync(
            $"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = DatosPrueba.ContrasenaPorDefecto });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errores").TryGetProperty("contrasenaTemporal", out _));
        Assert.DoesNotContain(Contrasena(2), problema.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, aceptada.StatusCode);
    }

    [Fact]
    public async Task Ninguna_respuesta_de_usuarios_ni_de_errores_contiene_contrasenas_hashes_ni_historial()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var admin = ClienteCon(fabrica, (await datos.CrearSesionDeAdministradorAsync()).Token);
        var id = await datos.CrearUsuarioAsync("expuesto");
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var actual = await CambiarCincoVecesAsync(fabrica, cliente);
        var respuestas = new List<string>
        {
            await (await cliente.PostAsJsonAsync(RutaCambio, new { contrasenaActual = actual, contrasenaNueva = Contrasena(4) })).Content.ReadAsStringAsync(),
            await (await admin.GetAsync("/api/usuarios")).Content.ReadAsStringAsync(),
            await (await admin.GetAsync($"/api/usuarios/{id}")).Content.ReadAsStringAsync(),
            await (await admin.PostAsJsonAsync($"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = Contrasena(1) })).Content.ReadAsStringAsync(),
        };

        foreach (var texto in respuestas)
        {
            Assert.DoesNotContain("hash", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("historial", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("v1.", texto, StringComparison.Ordinal);
            for (var numero = 1; numero <= 5; numero++)
            {
                Assert.DoesNotContain(Contrasena(numero), texto, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task El_historial_se_conserva_al_desactivar_y_reactivar_al_usuario()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var rol = await datos.CrearRolAsync("Seguridad", OpcionesMenu.SeguridadUsuarios);
        var admin = ClienteCon(fabrica, (await datos.CrearSesionDeAdministradorAsync()).Token);
        var id = await datos.CrearUsuarioAsync("intermitente", rolesIds: [rol.Id]);
        var cliente = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var actual = await CambiarCincoVecesAsync(fabrica, cliente);

        await admin.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Intermitente", activo = false });
        await admin.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Intermitente", activo = true });
        var nuevaSesion = ClienteCon(fabrica, (await datos.CrearSesionAsync(id)).Token);
        var reciente = await nuevaSesion.PostAsJsonAsync(RutaCambio, new { contrasenaActual = actual, contrasenaNueva = Contrasena(2) });

        Assert.Equal(HttpStatusCode.BadRequest, reciente.StatusCode);
        var problema = await reciente.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errores").TryGetProperty("contrasenaNueva", out _));
    }
}
