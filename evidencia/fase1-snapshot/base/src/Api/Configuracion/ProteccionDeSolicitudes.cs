using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Seguridad.Api.Configuracion;

public static class ProteccionDeSolicitudes
{
    public const string PoliticaInicioSesion = "inicio-sesion";
    public const string PoliticaCors = "front";

    public static IServiceCollection AgregarLimitesDeSolicitudes(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            opciones.AddPolicy(PoliticaInicioSesion, contexto =>
                VentanaPorIp(contexto, configuracion, "Seguridad:LimiteInicioSesion:SolicitudesPorMinuto", 10, "inicio-sesion"));

            opciones.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
                VentanaPorIp(contexto, configuracion, "Seguridad:LimiteGlobal:SolicitudesPorMinuto", 300, "global"));
        });

        return servicios;
    }

    public static IServiceCollection AgregarCorsDelFront(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddCors(opciones => opciones.AddPolicy(PoliticaCors, politica =>
        {
            var origenes = configuracion.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? [];
            if (origenes.Any(o => o == "*" || !Uri.TryCreate(o, UriKind.Absolute, out _)))
            {
                throw new InvalidOperationException("Cors:OrigenesPermitidos solo admite orígenes absolutos explícitos (no '*').");
            }

            politica.WithOrigins(origenes)
                .WithHeaders("Authorization", "Content-Type")
                .WithMethods("GET", "POST", "PUT");
        }));

        return servicios;
    }

    private static RateLimitPartition<string> VentanaPorIp(
        HttpContext contexto,
        IConfiguration configuracion,
        string claveConfiguracion,
        int valorPorDefecto,
        string prefijo)
    {
        var limite = configuracion.GetValue(claveConfiguracion, valorPorDefecto);
        var ip = contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
        return RateLimitPartition.GetFixedWindowLimiter(
            $"{prefijo}:{ip}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limite,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    }
}
