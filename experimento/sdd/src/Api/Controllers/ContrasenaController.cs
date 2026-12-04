using Api.Autenticacion;
using Api.Contratos;
using Api.Contratos.Autenticacion;
using Aplicacion.Autenticacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/autenticacion")]
public class ContrasenaController(CambiarContrasena cambiarContrasena) : ControllerBase
{
    [HttpPost("cambiar-contrasena")]
    [Authorize(Policy = PoliticasBase.SesionCualquiera)]
    public async Task<IActionResult> Cambiar([FromBody] SolicitudCambiarContrasena solicitud)
    {
        Response.Headers.CacheControl = "no-store";
        var resultado = await cambiarContrasena.EjecutarAsync(
            new CambiarContrasenaComando(solicitud.ContrasenaActual, solicitud.ContrasenaNueva),
            User.ComoActor(),
            User.ObtenerSesionId() ?? Guid.Empty);
        return resultado.EsExitoso ? NoContent() : resultado.ComoRespuesta();
    }
}
