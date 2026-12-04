using Api.Autenticacion;
using Api.Contratos.Menu;
using Aplicacion.Menu;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/opciones-menu")]
[Authorize(Policy = PoliticasBase.OpcionSeguridadRoles)]
public class OpcionesMenuController(ListarOpcionesMenu listarOpciones) : ControllerBase
{
    [HttpGet]
    public IActionResult Listar() =>
        Ok(listarOpciones.Ejecutar().Select(o => new OpcionMenuRespuesta(o.Codigo, o.Nombre)));
}
