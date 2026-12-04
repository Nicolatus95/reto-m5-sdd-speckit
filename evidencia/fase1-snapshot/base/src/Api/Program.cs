using Microsoft.Extensions.Options;
using Seguridad.Api.Configuracion;
using Seguridad.Aplicacion;
using Seguridad.Infraestructura;
using Seguridad.Infraestructura.Persistencia;
using Seguridad.Infraestructura.Seguridad;

var constructor = WebApplication.CreateBuilder(args);

constructor.WebHost.ConfigureKestrel(opciones =>
{
    opciones.AddServerHeader = false;
    opciones.Limits.MaxRequestBodySize = 64 * 1024;
});

constructor.Services
    .AgregarAplicacion()
    .AgregarInfraestructura(constructor.Configuration)
    .AgregarAutenticacionJwt()
    .AgregarAutorizacionPorOpcion()
    .AgregarLimitesDeSolicitudes(constructor.Configuration)
    .AgregarCorsDelFront(constructor.Configuration);

constructor.Services.AddControllers();
constructor.Services.AddExceptionHandler<ManejadorDeExcepciones>();
constructor.Services.AddProblemDetails();

var aplicacion = constructor.Build();

using (var alcance = aplicacion.Services.CreateScope())
{
    _ = alcance.ServiceProvider.GetRequiredService<IOptions<OpcionesJwt>>().Value;
    _ = alcance.ServiceProvider.GetRequiredService<IOptions<OpcionesHash>>().Value;
    var opcionesBaseDatos = alcance.ServiceProvider.GetRequiredService<IOptions<OpcionesBaseDatos>>().Value;
    if (opcionesBaseDatos.InicializarAlIniciar)
    {
        await alcance.ServiceProvider.GetRequiredService<InicializadorBaseDatos>().InicializarAsync(CancellationToken.None);
    }
}

aplicacion.UseExceptionHandler();
aplicacion.UsarEncabezadosDeSeguridad();
if (!aplicacion.Environment.IsDevelopment())
{
    aplicacion.UseHsts();
}

aplicacion.UseHttpsRedirection();
aplicacion.UseStatusCodePages();
aplicacion.UseCors(ProteccionDeSolicitudes.PoliticaCors);
aplicacion.UseRateLimiter();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.MapControllers();

await aplicacion.RunAsync();

public partial class Program;
