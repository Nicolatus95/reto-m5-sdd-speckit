using Microsoft.AspNetCore.Mvc;
using Seguridad.Api.Configuracion;
using Seguridad.Api.Contratos;
using Seguridad.Aplicacion.Roles;

namespace Seguridad.Api.Controllers;

[ApiController]
[Route("api/roles")]
[AutorizarOpcion(OpcionesDeMenu.SeguridadRoles)]
public sealed class RolesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] ListarRoles listar, CancellationToken cancelacion) =>
        Ok(await listar.EjecutarAsync(cancelacion));

    [HttpGet("opciones-menu")]
    public IActionResult ListarOpcionesDeMenu([FromServices] ListarOpcionesDeMenu listar) => Ok(listar.Ejecutar());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obtener(Guid id, [FromServices] ObtenerRol obtener, CancellationToken cancelacion) =>
        Ok(await obtener.EjecutarAsync(id, cancelacion));

    [HttpPost]
    public async Task<IActionResult> Crear(
        SolicitudGuardarRol solicitud,
        [FromServices] CrearRol crear,
        CancellationToken cancelacion)
    {
        var rol = await crear.EjecutarAsync(
            this.ObtenerActor(),
            new ComandoGuardarRol(solicitud.Nombre, solicitud.Descripcion, solicitud.Opciones),
            cancelacion);
        return CreatedAtAction(nameof(Obtener), new { id = rol.Id }, rol);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        SolicitudGuardarRol solicitud,
        [FromServices] EditarRol editar,
        CancellationToken cancelacion) =>
        Ok(await editar.EjecutarAsync(
            this.ObtenerActor(),
            id,
            new ComandoGuardarRol(solicitud.Nombre, solicitud.Descripcion, solicitud.Opciones),
            cancelacion));
}
