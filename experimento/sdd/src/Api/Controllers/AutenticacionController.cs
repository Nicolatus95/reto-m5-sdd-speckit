using Api.Autenticacion;
using Api.Contratos;
using Api.Contratos.Autenticacion;
using Aplicacion.Autenticacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/autenticacion")]
public class AutenticacionController(IniciarSesion iniciarSesion, CerrarSesion cerrarSesion) : ControllerBase
{
    [HttpPost("iniciar-sesion")]
    [AllowAnonymous]
    public async Task<IActionResult> IniciarSesion([FromBody] SolicitudIniciarSesion solicitud)
    {
        Response.Headers.CacheControl = "no-store";
        var resultado = await iniciarSesion.EjecutarAsync(
            new IniciarSesionComando(solicitud.NombreUsuario, solicitud.Contrasena));
        if (!resultado.EsExitoso)
        {
            return resultado.ComoRespuesta();
        }

        var sesion = resultado.Valor;
        return Ok(new RespuestaIniciarSesion(
            sesion.Token,
            "Bearer",
            sesion.ExpiraAbsolutaUtc,
            sesion.InactividadMinutos,
            new UsuarioSesion(sesion.UsuarioId, sesion.NombreUsuario, sesion.NombreCompleto, sesion.DebeCambiarContrasena, sesion.ContrasenaCaducada)));
    }

    [HttpPost("cerrar-sesion")]
    [Authorize(Policy = PoliticasBase.SesionCualquiera)]
    public async Task<IActionResult> CerrarSesion()
    {
        var resultado = await cerrarSesion.EjecutarAsync(
            User.ObtenerSesionId() ?? Guid.Empty,
            User.ObtenerUsuarioId() ?? Guid.Empty,
            User.ObtenerNombreUsuario());
        return resultado.EsExitoso ? NoContent() : resultado.ComoRespuesta();
    }
}
