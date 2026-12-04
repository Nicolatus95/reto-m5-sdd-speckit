using Microsoft.AspNetCore.Mvc;
using Seguridad.Api.Configuracion;
using Seguridad.Api.Contratos;
using Seguridad.Aplicacion.Usuarios;

namespace Seguridad.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[AutorizarOpcion(OpcionesDeMenu.SeguridadUsuarios)]
public sealed class UsuariosController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromServices] ListarUsuarios listar,
        CancellationToken cancelacion,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 20) =>
        Ok(await listar.EjecutarAsync(pagina, tamanoPagina, cancelacion));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obtener(Guid id, [FromServices] ObtenerUsuario obtener, CancellationToken cancelacion) =>
        Ok(await obtener.EjecutarAsync(id, cancelacion));

    [HttpPost]
    public async Task<IActionResult> Crear(
        SolicitudCrearUsuario solicitud,
        [FromServices] CrearUsuario crear,
        CancellationToken cancelacion)
    {
        var usuario = await crear.EjecutarAsync(
            this.ObtenerActor(),
            new ComandoCrearUsuario(solicitud.NombreUsuario, solicitud.NombreCompleto, solicitud.ContrasenaTemporal, solicitud.RolesIds),
            cancelacion);
        return CreatedAtAction(nameof(Obtener), new { id = usuario.Id }, usuario);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        SolicitudEditarUsuario solicitud,
        [FromServices] EditarUsuario editar,
        CancellationToken cancelacion) =>
        Ok(await editar.EjecutarAsync(this.ObtenerActor(), id, new ComandoEditarUsuario(solicitud.NombreCompleto), cancelacion));

    [HttpPost("{id:guid}/desactivar")]
    public async Task<IActionResult> Desactivar(Guid id, [FromServices] DesactivarUsuario desactivar, CancellationToken cancelacion)
    {
        await desactivar.EjecutarAsync(this.ObtenerActor(), id, cancelacion);
        return NoContent();
    }

    [HttpPost("{id:guid}/activar")]
    public async Task<IActionResult> Activar(Guid id, [FromServices] ActivarUsuario activar, CancellationToken cancelacion)
    {
        await activar.EjecutarAsync(this.ObtenerActor(), id, cancelacion);
        return NoContent();
    }

    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> AsignarRoles(
        Guid id,
        SolicitudAsignarRoles solicitud,
        [FromServices] AsignarRolesAUsuario asignar,
        CancellationToken cancelacion) =>
        Ok(await asignar.EjecutarAsync(this.ObtenerActor(), id, solicitud.RolesIds, cancelacion));
}
