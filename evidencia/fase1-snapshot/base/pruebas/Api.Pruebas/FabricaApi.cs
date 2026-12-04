using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Seguridad.Infraestructura.Persistencia;

namespace Seguridad.Api.Pruebas;

public sealed class FabricaApi : WebApplicationFactory<Program>
{
    public const string ContrasenaInicialAdmin = "Inicial#Clave2026";
    public const string ContrasenaFinalAdmin = "Definitiva#Clave2026";
    public const string ClaveJwt = "clave-jwt-solo-para-pruebas-con-mas-de-32-caracteres";

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly Lazy<Task> _administradorListo;

    public int LimiteInicioSesion { get; init; } = 10_000;

    public FabricaApi()
    {
        _administradorListo = new Lazy<Task>(PrepararAdministradorAsync);
    }

    protected override void ConfigureWebHost(IWebHostBuilder constructor)
    {
        _conexion.Open();
        constructor.UseEnvironment("Testing");
        constructor.UseSetting("ConnectionStrings:Seguridad", "Server=no-se-usa");
        constructor.UseSetting("BaseDatos:InicializarAlIniciar", "false");
        constructor.UseSetting("Jwt:Clave", ClaveJwt);
        constructor.UseSetting("Seguridad:Hash:Iteraciones", "10000");
        constructor.UseSetting("Seguridad:AdministradorInicial:Contrasena", ContrasenaInicialAdmin);
        constructor.UseSetting("Seguridad:LimiteInicioSesion:SolicitudesPorMinuto", LimiteInicioSesion.ToString());
        constructor.UseSetting("Seguridad:LimiteGlobal:SolicitudesPorMinuto", "100000");
        constructor.UseSetting("Cors:OrigenesPermitidos:0", "https://front.ejemplo.test");

        constructor.ConfigureServices(servicios =>
        {
            servicios.RemoveAll<DbContextOptions<ContextoSeguridad>>();
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoSeguridad>>();
            servicios.AddDbContext<ContextoSeguridad>(opciones => opciones.UseSqlite(_conexion));
        });
    }

    protected override IHost CreateHost(IHostBuilder constructor)
    {
        var host = base.CreateHost(constructor);
        using var alcance = host.Services.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoSeguridad>();
        contexto.Database.EnsureCreated();
        alcance.ServiceProvider.GetRequiredService<InicializadorBaseDatos>().SembrarAsync(CancellationToken.None).GetAwaiter().GetResult();
        return host;
    }

    public async Task<HttpClient> ClienteAdministradorAsync()
    {
        await _administradorListo.Value;
        var token = await ObtenerTokenAsync("admin", ContrasenaFinalAdmin);
        return ClienteConToken(token);
    }

    public HttpClient ClienteConToken(string token)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    public async Task<string> ObtenerTokenAsync(string usuario, string contrasena)
    {
        var respuesta = await CreateClient().PostAsJsonAsync("/api/autenticacion/inicio-sesion", new { nombreUsuario = usuario, contrasena });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.LeerJsonAsync()).GetProperty("token").GetString()!;
    }

    public async Task<UsuarioDePrueba> CrearUsuarioConAccesoAsync(params string[] opciones)
    {
        var admin = await ClienteAdministradorAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..10];

        var rolRespuesta = await admin.PostAsJsonAsync("/api/roles", new { nombre = $"Rol-{sufijo}", opciones });
        rolRespuesta.EnsureSuccessStatusCode();
        var rolId = (await rolRespuesta.LeerJsonAsync()).GetProperty("id").GetGuid();

        var nombreUsuario = $"u{sufijo}";
        var usuarioRespuesta = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new { nombreUsuario, nombreCompleto = "Usuario de Prueba", contrasenaTemporal = "Temporal#Clave123", rolesIds = new[] { rolId } });
        usuarioRespuesta.EnsureSuccessStatusCode();
        var usuarioId = (await usuarioRespuesta.LeerJsonAsync()).GetProperty("id").GetGuid();

        const string contrasena = "Personal#Clave12345";
        var tokenTemporal = await ObtenerTokenAsync(nombreUsuario, "Temporal#Clave123");
        var cambio = await ClienteConToken(tokenTemporal).PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = "Temporal#Clave123", contrasenaNueva = contrasena });
        cambio.EnsureSuccessStatusCode();

        var token = await ObtenerTokenAsync(nombreUsuario, contrasena);
        return new UsuarioDePrueba(usuarioId, nombreUsuario, contrasena, rolId, token, ClienteConToken(token));
    }

    private async Task PrepararAdministradorAsync()
    {
        var token = await ObtenerTokenAsync("admin", ContrasenaInicialAdmin);
        var respuesta = await ClienteConToken(token).PostAsJsonAsync(
            "/api/autenticacion/cambio-contrasena",
            new { contrasenaActual = ContrasenaInicialAdmin, contrasenaNueva = ContrasenaFinalAdmin });
        respuesta.EnsureSuccessStatusCode();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _conexion.Dispose();
        }
    }
}

public sealed record UsuarioDePrueba(Guid Id, string NombreUsuario, string Contrasena, Guid RolId, string Token, HttpClient Cliente);

public static class ExtensionesDeRespuesta
{
    public static async Task<JsonElement> LeerJsonAsync(this HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>());
}
