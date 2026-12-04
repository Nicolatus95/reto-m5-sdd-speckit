using Api.Autenticacion;
using Api.Contratos;
using Api.Contratos.Menu;
using Aplicacion.Menu;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/menu")]
public class MenuController(ObtenerMenuDeUsuario obtenerMenu) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PoliticasBase.SesionConContrasenaVigente)]
    public async Task<IActionResult> Obtener()
    {
        var resultado = await obtenerMenu.EjecutarAsync(User.ObtenerUsuarioId() ?? Guid.Empty);
        return resultado.EsExitoso
            ? Ok(resultado.Valor.Select(o => new OpcionMenuRespuesta(o.Codigo, o.Nombre)))
            : resultado.ComoRespuesta();
    }
}
