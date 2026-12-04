using Aplicacion.Comun;
using Dominio.Constantes;
using Infraestructura.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Api.Pruebas.Apoyo;

public class FabricaApi : WebApplicationFactory<Program>
{
    public const string ContrasenaAdministrador = "Zx9!kQm2#Lp7";
    public const string OrigenPermitido = "https://front.ejemplo.test";
    public const int IteracionesHash = 1000;

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public FabricaApi()
    {
        _conexion.Open();
    }

    public FakeTimeProvider Reloj { get; } = new(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuracion) =>
            configuracion.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Seguridad"] = "Server=no-se-usa",
                ["Seguridad:AplicarMigraciones"] = "false",
                ["Seguridad:AdministradorInicial:Contrasena"] = ContrasenaAdministrador,
                ["Seguridad:Hash:Iteraciones"] = IteracionesHash.ToString(),
                ["Cors:OrigenesPermitidos:0"] = OrigenPermitido,
            }));

        builder.ConfigureServices(servicios =>
        {
            foreach (var descriptor in servicios
                         .Where(d => d.ServiceType.GetGenericArguments().Contains(typeof(SeguridadDbContext)))
                         .ToList())
            {
                servicios.Remove(descriptor);
            }

            servicios.AddDbContext<SeguridadDbContext>(o => o.UseSqlite(_conexion));
            servicios.AddScoped(proveedor =>
            {
                var db = proveedor.GetRequiredService<SeguridadDbContext>();
                db.Database.EnsureCreated();
                return new InicializadorDatos(
                    db,
                    proveedor.GetRequiredService<Aplicacion.Abstracciones.IHasheadorContrasena>(),
                    proveedor.GetRequiredService<OpcionesSeguridad>(),
                    proveedor.GetRequiredService<TimeProvider>());
            });

            servicios.RemoveAll<TimeProvider>();
            servicios.AddSingleton<TimeProvider>(Reloj);

            servicios.AddControllers().AddApplicationPart(typeof(PruebasController).Assembly);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _conexion.Dispose();
        }
    }

    public static IReadOnlyList<string> CodigosDeOpciones => OpcionesMenu.Todas;
}
