using Api.Autenticacion;
using Api.Contratos;
using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Api.Middleware;

public class ResultadoAutorizacion(ILogger<ResultadoAutorizacion> registro) : IAuthorizationMiddlewareResultHandler
{
    public async Task HandleAsync(
        RequestDelegate siguiente,
        HttpContext contexto,
        AuthorizationPolicy politica,
        PolicyAuthorizationResult resultado)
    {
        if (resultado.Succeeded)
        {
            await siguiente(contexto);
            return;
        }

        if (resultado.Challenged || contexto.User.Identity?.IsAuthenticated != true)
        {
            await RespuestasProblema.EscribirAsync(contexto, Error.NoAutenticado());
            return;
        }

        var motivos = resultado.AuthorizationFailure?.FailureReasons.Select(r => r.Message).ToList() ?? [];
        if (motivos.Contains(PoliticasBase.MotivoContrasenaCaducada))
        {
            await RespuestasProblema.EscribirAsync(contexto, Error.ContrasenaCaducada());
            return;
        }

        if (motivos.Contains(PoliticasBase.MotivoCambioContrasena))
        {
            await RespuestasProblema.EscribirAsync(contexto, Error.CambioContrasenaRequerido());
            return;
        }

        await RegistrarRechazoAsync(contexto);
        await RespuestasProblema.EscribirAsync(contexto, Error.Prohibido());
    }

    private async Task RegistrarRechazoAsync(HttpContext contexto)
    {
        try
        {
            var servicios = contexto.RequestServices;
            await servicios.GetRequiredService<RegistrarEventoSeguridad>().RegistrarAsync(
                contexto.User.ObtenerUsuarioId(),
                contexto.User.ObtenerNombreUsuario(),
                AccionSeguridad.RechazoPorPermiso,
                ResultadoSeguridad.Rechazado,
                detalle: $"{contexto.Request.Method} {contexto.Request.Path}");
            await servicios.GetRequiredService<IUnidadDeTrabajo>().GuardarCambiosAsync();
        }
        catch (Exception excepcion)
        {
            registro.LogWarning(excepcion, "No se pudo registrar el rechazo por permiso.");
        }
    }
}
