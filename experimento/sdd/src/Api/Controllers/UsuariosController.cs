using Api.Autenticacion;
using Api.Contratos;
using Api.Contratos.Usuarios;
using Aplicacion.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = PoliticasBase.OpcionSeguridadUsuarios)]
public class UsuariosController(
    AltaUsuario altaUsuario,
    ConsultarUsuario consultarUsuario,
    ListarUsuarios listarUsuarios,
    EditarUsuario editarUsuario,
    AsignarRolesAUsuario asignarRoles,
    RestablecerContrasena restablecerContrasena) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int? pagina, [FromQuery] int? tamano)
    {
        var resultado = await listarUsuarios.EjecutarAsync(pagina, tamano);
        if (!resultado.EsExitoso)
        {
            return resultado.ComoRespuesta();
        }

        var datos = resultado.Valor;
        return Ok(new PaginaUsuarios(datos.Elementos.Select(Convertir).ToList(), datos.NumeroPagina, datos.Tamano, datos.Total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Consultar(Guid id)
    {
        var resultado = await consultarUsuario.EjecutarAsync(id);
        return resultado.EsExitoso ? Ok(Convertir(resultado.Valor)) : resultado.ComoRespuesta();
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] SolicitudAltaUsuario solicitud)
    {
        var resultado = await altaUsuario.EjecutarAsync(
            new AltaUsuarioComando(solicitud.NombreUsuario, solicitud.NombreCompleto, solicitud.ContrasenaInicial, solicitud.RolesIds),
            User.ComoActor());
        return resultado.EsExitoso
            ? CreatedAtAction(nameof(Consultar), new { id = resultado.Valor.Id }, Convertir(resultado.Valor))
            : resultado.ComoRespuesta();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] SolicitudEditarUsuario solicitud)
    {
        var resultado = await editarUsuario.EjecutarAsync(
            id, new EditarUsuarioComando(solicitud.NombreCompleto, solicitud.Activo), User.ComoActor());
        return resultado.EsExitoso ? Ok(Convertir(resultado.Valor)) : resultado.ComoRespuesta();
    }

    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> AsignarRoles(Guid id, [FromBody] SolicitudAsignarRoles solicitud)
    {
        var resultado = await asignarRoles.EjecutarAsync(id, solicitud.RolesIds, User.ComoActor());
        return resultado.EsExitoso ? Ok(Convertir(resultado.Valor)) : resultado.ComoRespuesta();
    }

    [HttpPost("{id:guid}/restablecer-contrasena")]
    public async Task<IActionResult> RestablecerContrasena(Guid id, [FromBody] SolicitudRestablecerContrasena solicitud)
    {
        var resultado = await restablecerContrasena.EjecutarAsync(id, solicitud.ContrasenaTemporal, User.ComoActor());
        return resultado.EsExitoso ? NoContent() : resultado.ComoRespuesta();
    }

    private static Usuario Convertir(UsuarioDto usuario) =>
        new(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.Activo,
            usuario.DebeCambiarContrasena,
            usuario.Bloqueado,
            usuario.Roles.Select(r => new RolResumen(r.Id, r.Nombre)).ToList());
}
