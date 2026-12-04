using Microsoft.AspNetCore.Authorization;
using Seguridad.Aplicacion.Menu;
using Seguridad.Aplicacion.Roles;

namespace Seguridad.Api.Configuracion;

public sealed class RequisitoOpcionMenu(string codigoOpcion) : IAuthorizationRequirement
{
    public string CodigoOpcion { get; } = codigoOpcion;
}

public sealed class AutorizarOpcionAttribute(string codigoOpcion) : AuthorizeAttribute($"{PoliticasDeAutorizacion.PrefijoOpcion}{codigoOpcion}");

public static class PoliticasDeAutorizacion
{
    public const string PrefijoOpcion = "Opcion:";
    public const string UsuarioAutenticado = "UsuarioAutenticado";
}

public sealed class ManejadorRequisitoOpcionMenu(ObtenerMenuDeUsuario obtenerMenu)
    : AuthorizationHandler<RequisitoOpcionMenu>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, RequisitoOpcionMenu requisito)
    {
        if (!ClaimsDeSesion.TryObtenerIdentificadores(contexto.User, out var usuarioId, out _))
        {
            return;
        }

        var cancelacion = (contexto.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        var menu = await obtenerMenu.EjecutarAsync(usuarioId, cancelacion);
        if (menu.Contains(requisito.CodigoOpcion))
        {
            contexto.Succeed(requisito);
        }
    }
}

public static class AutorizacionExtensiones
{
    public static IServiceCollection AgregarAutorizacionPorOpcion(this IServiceCollection servicios)
    {
        servicios.AddScoped<IAuthorizationHandler, ManejadorRequisitoOpcionMenu>();
        servicios.AddAuthorization(opciones =>
        {
            var usuarioAutenticado = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            opciones.DefaultPolicy = usuarioAutenticado;
            opciones.FallbackPolicy = usuarioAutenticado;
            opciones.AddPolicy(PoliticasDeAutorizacion.UsuarioAutenticado, usuarioAutenticado);

            foreach (var codigo in new ListarOpcionesDeMenu().Ejecutar())
            {
                opciones.AddPolicy(
                    $"{PoliticasDeAutorizacion.PrefijoOpcion}{codigo}",
                    politica => politica.RequireAuthenticatedUser().AddRequirements(new RequisitoOpcionMenu(codigo)));
            }
        });

        return servicios;
    }
}
