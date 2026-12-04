using Api.Autenticacion;
using Api.Contratos;
using Api.Middleware;
using Aplicacion.Comun;
using Dominio.Reglas;
using Infraestructura;
using Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

namespace Api;

public static class ExtensionesApi
{
    private const string PoliticaCors = "FrontWeb";

    public static IServiceCollection AgregarApi(this IServiceCollection servicios)
    {
        servicios.AddSingleton(proveedor =>
        {
            var opciones = new OpcionesSeguridad();
            proveedor.GetRequiredService<IConfiguration>().GetSection(OpcionesSeguridad.Seccion).Bind(opciones);
            return opciones;
        });
        servicios.AddSingleton(proveedor => proveedor.GetRequiredService<OpcionesSeguridad>().CrearPoliticaContrasena());
        servicios.AddSingleton(proveedor => proveedor.GetRequiredService<OpcionesSeguridad>().CrearPoliticaBloqueo());
        servicios.AddSingleton(proveedor => proveedor.GetRequiredService<OpcionesSeguridad>().CrearPoliticaSesion());
        servicios.AddSingleton(proveedor => proveedor.GetRequiredService<OpcionesSeguridad>().CrearPoliticaVigenciaContrasena());
        servicios.AddSingleton(proveedor => proveedor.GetRequiredService<OpcionesSeguridad>().CrearPoliticaHistorialContrasena());

        servicios.AgregarInfraestructura();
        RegistrarCasosDeUso(servicios);

        servicios.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
            .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
        servicios.AgregarRespuestaDeValidacion();
        servicios.AddOpenApi();

        servicios.AddProblemDetails(o => o.CustomizeProblemDetails = contexto =>
        {
            var problema = contexto.ProblemDetails;
            if (!problema.Extensions.ContainsKey("codigo"))
            {
                problema.Extensions["codigo"] = problema.Status switch
                {
                    StatusCodes.Status404NotFound => "no_encontrado",
                    >= 500 => "error_interno",
                    _ => "validacion",
                };
            }
        });
        servicios.AddExceptionHandler<ManejadorExcepciones>();

        servicios.AddAuthentication(ReclamosSesion.Esquema)
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, AutenticacionTokenOpaco>(
                ReclamosSesion.Esquema, null);
        servicios.AgregarPoliticasBase();
        servicios.AgregarPoliticasOpcionMenu();
        servicios.AddSingleton<IAuthorizationMiddlewareResultHandler, ResultadoAutorizacion>();

        servicios.AddCors();
        servicios.AddOptions<CorsOptions>().Configure<IConfiguration>((o, configuracion) =>
        {
            var origenes = configuracion.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? [];
            o.AddPolicy(PoliticaCors, p => p.WithOrigins(origenes).WithHeaders("Authorization", "Content-Type").AllowAnyMethod());
        });

        servicios.Configure<ForwardedHeadersOptions>(o =>
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
        return servicios;
    }

    public static WebApplication UsarApi(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseStatusCodePages();
        app.Use(async (contexto, siguiente) =>
        {
            if (contexto.Request.Path.StartsWithSegments("/api/autenticacion"))
            {
                contexto.Response.Headers.CacheControl = "no-store";
            }

            await siguiente();
        });
        app.UseCors(PoliticaCors);
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        return app;
    }

    public static async Task InicializarAsync(this WebApplication app)
    {
        await using var alcance = app.Services.CreateAsyncScope();
        var opciones = alcance.ServiceProvider.GetRequiredService<OpcionesSeguridad>();
        if (opciones.AplicarMigraciones)
        {
            await alcance.ServiceProvider.GetRequiredService<SeguridadDbContext>().Database.MigrateAsync();
        }

        await alcance.ServiceProvider.GetRequiredService<InicializadorDatos>().EjecutarAsync();
    }

    private static void RegistrarCasosDeUso(IServiceCollection servicios)
    {
        var tipos = typeof(ICasoDeUso).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ICasoDeUso).IsAssignableFrom(t));
        foreach (var tipo in tipos)
        {
            servicios.AddScoped(tipo);
        }
    }
}
