using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Infraestructura.Persistencia;
using Infraestructura.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infraestructura;

public static class ExtensionesInfraestructura
{
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection servicios)
    {
        servicios.AddDbContext<SeguridadDbContext>((proveedor, o) =>
        {
            var cadena = proveedor.GetRequiredService<IConfiguration>().GetConnectionString("Seguridad")
                ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Seguridad'.");
            o.UseSqlServer(cadena);
        });
        servicios.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
        servicios.AddScoped<IRepositorioRoles, RepositorioRoles>();
        servicios.AddScoped<IRepositorioSesiones, RepositorioSesiones>();
        servicios.AddScoped<IRepositorioEventosSeguridad, RepositorioEventosSeguridad>();
        servicios.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        servicios.AddScoped<InicializadorDatos>();
        servicios.AddSingleton<IGeneradorTokens, GeneradorTokens>();
        servicios.AddSingleton<IHasheadorContrasena>(proveedor =>
            new HasheadorPbkdf2(proveedor.GetRequiredService<OpcionesSeguridad>().Hash.Iteraciones));
        servicios.AddSingleton(TimeProvider.System);
        return servicios;
    }
}
