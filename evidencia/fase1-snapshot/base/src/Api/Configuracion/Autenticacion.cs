using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Seguridad.Aplicacion.Sesiones;
using Seguridad.Infraestructura.Seguridad;

namespace Seguridad.Api.Configuracion;

public static class AutenticacionExtensiones
{
    public static IServiceCollection AgregarAutenticacionJwt(this IServiceCollection servicios)
    {
        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        servicios.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>>((opciones, jwt) =>
            {
                opciones.MapInboundClaims = false;
                opciones.TokenValidationParameters = jwt.Value.CrearParametrosDeValidacion();
                opciones.Events = new JwtBearerEvents { OnTokenValidated = ValidarSesionVigenteAsync };
            });

        return servicios;
    }

    private static async Task ValidarSesionVigenteAsync(TokenValidatedContext contexto)
    {
        if (contexto.Principal is null
            || !ClaimsDeSesion.TryObtenerIdentificadores(contexto.Principal, out var usuarioId, out var sesionId))
        {
            contexto.Fail("El token no contiene los identificadores de sesión.");
            return;
        }

        var validarSesion = contexto.HttpContext.RequestServices.GetRequiredService<ValidarSesion>();
        if (!await validarSesion.EjecutarAsync(sesionId, usuarioId, contexto.HttpContext.RequestAborted))
        {
            contexto.Fail("La sesión no está vigente.");
        }
    }
}
