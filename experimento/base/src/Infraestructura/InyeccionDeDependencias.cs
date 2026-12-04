using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Infraestructura.Persistencia;
using Seguridad.Infraestructura.Seguridad;

namespace Seguridad.Infraestructura;

public static class InyeccionDeDependencias
{
    public const string NombreCadenaConexion = "Seguridad";

    public static IServiceCollection AgregarInfraestructura(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.TryAddSingleton(TimeProvider.System);

        servicios.AddDbContext<ContextoSeguridad>(opciones =>
        {
            var cadena = configuracion.GetConnectionString(NombreCadenaConexion);
            if (string.IsNullOrWhiteSpace(cadena))
            {
                throw new InvalidOperationException($"Falta la cadena de conexión '{NombreCadenaConexion}'.");
            }

            opciones.UseSqlServer(cadena, sql => sql.EnableRetryOnFailure());
        });

        servicios.AddOptions<OpcionesJwt>().Bind(configuracion.GetSection(OpcionesJwt.Seccion)).ValidateDataAnnotations().ValidateOnStart();
        servicios.AddOptions<OpcionesHash>().Bind(configuracion.GetSection(OpcionesHash.Seccion)).ValidateDataAnnotations().ValidateOnStart();
        servicios.AddOptions<OpcionesAdministradorInicial>().Bind(configuracion.GetSection(OpcionesAdministradorInicial.Seccion)).ValidateDataAnnotations();
        servicios.AddOptions<OpcionesBaseDatos>().Bind(configuracion.GetSection(OpcionesBaseDatos.Seccion));

        servicios.AddSingleton<IHasheadorContrasena, HasheadorContrasenaPbkdf2>();
        servicios.AddSingleton<IEmisorTokens, EmisorTokensJwt>();

        servicios.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
        servicios.AddScoped<IRepositorioRoles, RepositorioRoles>();
        servicios.AddScoped<IRepositorioSesiones, RepositorioSesiones>();
        servicios.AddScoped<IRegistroAuditoria, RegistroAuditoriaEf>();
        servicios.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajoEf>();
        servicios.AddScoped<InicializadorBaseDatos>();

        return servicios;
    }
}
