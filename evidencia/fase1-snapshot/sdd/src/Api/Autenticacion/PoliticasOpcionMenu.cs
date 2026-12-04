using Aplicacion.Menu;
using Dominio.Constantes;
using Microsoft.AspNetCore.Authorization;

namespace Api.Autenticacion;

public static class PoliticasOpcionMenu
{
    public static IServiceCollection AgregarPoliticasOpcionMenu(this IServiceCollection servicios)
    {
        servicios.AddScoped<IAuthorizationHandler, OpcionHandler>();
        servicios.AddOptions<AuthorizationOptions>().Configure(o =>
        {
            foreach (var codigo in OpcionesMenu.Todas)
            {
                o.AddPolicy(
                    PoliticasBase.PoliticaDeOpcion(codigo),
                    PoliticasBase.ConstruirBase()
                        .AddRequirements(new ContrasenaVigenteRequisito(), new OpcionRequisito(codigo))
                        .Build());
            }
        });
        return servicios;
    }
}

public sealed class OpcionRequisito(string codigo) : IAuthorizationRequirement
{
    public string Codigo { get; } = codigo;
}

public sealed class OpcionHandler(ObtenerMenuDeUsuario obtenerMenu) : AuthorizationHandler<OpcionRequisito>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, OpcionRequisito requisito)
    {
        if (contexto.User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return;
        }

        var menu = await obtenerMenu.EjecutarAsync(usuarioId);
        if (menu.EsExitoso && menu.Valor.Any(o => o.Codigo == requisito.Codigo))
        {
            contexto.Succeed(requisito);
        }
        else
        {
            contexto.Fail(new AuthorizationFailureReason(this, PoliticasBase.MotivoProhibido));
        }
    }
}
