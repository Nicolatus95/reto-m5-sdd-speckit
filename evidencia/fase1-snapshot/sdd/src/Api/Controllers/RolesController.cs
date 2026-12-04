using Api.Autenticacion;
using Api.Contratos;
using Api.Contratos.Roles;
using Aplicacion.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Policy = PoliticasBase.OpcionSeguridadRoles)]
public class RolesController(AltaRol altaRol, ConsultarRol consultarRol, EditarRol editarRol, ListarRoles listarRoles)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int? pagina, [FromQuery] int? tamano)
    {
        var resultado = await listarRoles.EjecutarAsync(pagina, tamano);
        if (!resultado.EsExitoso)
        {
            return resultado.ComoRespuesta();
        }

        var datos = resultado.Valor;
        return Ok(new PaginaRoles(
            datos.Elementos.Select(Convertir).ToList(), datos.NumeroPagina, datos.Tamano, datos.Total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Consultar(Guid id)
    {
        var resultado = await consultarRol.EjecutarAsync(id);
        return resultado.EsExitoso ? Ok(Convertir(resultado.Valor)) : resultado.ComoRespuesta();
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] SolicitudRol solicitud)
    {
        var resultado = await altaRol.EjecutarAsync(Convertir(solicitud), User.ComoActor());
        return resultado.EsExitoso
            ? CreatedAtAction(nameof(Consultar), new { id = resultado.Valor.Id }, Convertir(resultado.Valor))
            : resultado.ComoRespuesta();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] SolicitudRol solicitud)
    {
        var resultado = await editarRol.EjecutarAsync(id, Convertir(solicitud), User.ComoActor());
        return resultado.EsExitoso ? Ok(Convertir(resultado.Valor)) : resultado.ComoRespuesta();
    }

    private static SolicitudRolComando Convertir(SolicitudRol solicitud) => new(solicitud.Nombre, solicitud.Opciones);

    private static Rol Convertir(RolDto rol) => new(rol.Id, rol.Nombre, rol.Opciones);
}
