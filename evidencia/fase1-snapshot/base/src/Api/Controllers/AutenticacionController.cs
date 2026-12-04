using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Seguridad.Api.Configuracion;
using Seguridad.Api.Contratos;
using Seguridad.Aplicacion.Menu;
using Seguridad.Aplicacion.Sesiones;

namespace Seguridad.Api.Controllers;

[ApiController]
[Route("api/autenticacion")]
public sealed class AutenticacionController : ControllerBase
{
    [HttpPost("inicio-sesion")]
    [AllowAnonymous]
    [EnableRateLimiting(ProteccionDeSolicitudes.PoliticaInicioSesion)]
    public async Task<IActionResult> IniciarSesion(
        SolicitudInicioSesion solicitud,
        [FromServices] IniciarSesion iniciarSesion,
        CancellationToken cancelacion)
    {
        var resultado = await iniciarSesion.EjecutarAsync(
            new ComandoIniciarSesion(solicitud.NombreUsuario, solicitud.Contrasena, HttpContext.Connection.RemoteIpAddress?.ToString()),
            cancelacion);

        return Ok(new
        {
            tipoToken = "Bearer",
            token = resultado.Token,
            expiraEn = resultado.ExpiraEn,
            requiereCambioContrasena = resultado.RequiereCambioContrasena,
            usuario = new { id = resultado.UsuarioId, nombreUsuario = resultado.NombreUsuario, nombreCompleto = resultado.NombreCompleto }
        });
    }

    [HttpPost("cierre-sesion")]
    public async Task<IActionResult> CerrarSesion([FromServices] CerrarSesion cerrarSesion, CancellationToken cancelacion)
    {
        await cerrarSesion.EjecutarAsync(this.ObtenerActor(), cancelacion);
        return NoContent();
    }

    [HttpPost("cambio-contrasena")]
    public async Task<IActionResult> CambiarContrasena(
        SolicitudCambioContrasena solicitud,
        [FromServices] CambiarContrasena cambiarContrasena,
        CancellationToken cancelacion)
    {
        await cambiarContrasena.EjecutarAsync(
            this.ObtenerActor(),
            new ComandoCambiarContrasena(solicitud.ContrasenaActual, solicitud.ContrasenaNueva),
            cancelacion);
        return NoContent();
    }
}

[ApiController]
[Route("api/menu")]
public sealed class MenuController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obtener([FromServices] ObtenerMenuDeUsuario obtenerMenu, CancellationToken cancelacion)
    {
        var actor = this.ObtenerActor();
        return Ok(await obtenerMenu.EjecutarAsync(actor.UsuarioId, cancelacion));
    }
}
