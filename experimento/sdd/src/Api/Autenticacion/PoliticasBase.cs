using Microsoft.AspNetCore.Authorization;

namespace Api.Autenticacion;

public static class PoliticasBase
{
    public const string SesionCualquiera = "SesionCualquiera";
    public const string SesionConContrasenaVigente = "SesionConContrasenaVigente";
    public const string PrefijoOpcion = "Opcion:";
    public const string MotivoCambioContrasena = "cambio_contrasena_requerido";
    public const string MotivoContrasenaCaducada = "contrasena_caducada";
    public const string MotivoProhibido = "prohibido";

    public const string OpcionSeguridadRoles = PrefijoOpcion + Dominio.Constantes.OpcionesMenu.SeguridadRoles;
    public const string OpcionSeguridadUsuarios = PrefijoOpcion + Dominio.Constantes.OpcionesMenu.SeguridadUsuarios;

    public static string PoliticaDeOpcion(string codigo) => PrefijoOpcion + codigo;

    public static IServiceCollection AgregarPoliticasBase(this IServiceCollection servicios)
    {
        servicios.AddSingleton<IAuthorizationHandler, ContrasenaVigenteHandler>();
        servicios.AddAuthorizationBuilder()
            .SetFallbackPolicy(ConstruirBase().AddRequirements(new ContrasenaVigenteRequisito()).Build())
            .AddPolicy(SesionCualquiera, ConstruirBase().Build())
            .AddPolicy(SesionConContrasenaVigente, ConstruirBase().AddRequirements(new ContrasenaVigenteRequisito()).Build());
        return servicios;
    }

    internal static AuthorizationPolicyBuilder ConstruirBase() =>
        new AuthorizationPolicyBuilder(ReclamosSesion.Esquema).RequireAuthenticatedUser();
}

public sealed class ContrasenaVigenteRequisito : IAuthorizationRequirement;

public sealed class ContrasenaVigenteHandler : AuthorizationHandler<ContrasenaVigenteRequisito>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext contexto, ContrasenaVigenteRequisito requisito)
    {
        if (contexto.User.TieneCambioDeContrasenaPendiente())
        {
            var motivo = contexto.User.TieneContrasenaCaducada()
                ? PoliticasBase.MotivoContrasenaCaducada
                : PoliticasBase.MotivoCambioContrasena;
            contexto.Fail(new AuthorizationFailureReason(this, motivo));
        }
        else
        {
            contexto.Succeed(requisito);
        }

        return Task.CompletedTask;
    }
}
