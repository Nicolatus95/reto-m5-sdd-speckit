using Dominio.Constantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Pruebas.Apoyo;

/// <summary>Endpoints auxiliares que solo existen en las pruebas para ejercitar autorización y errores.</summary>
[ApiController]
[Route("pruebas")]
public class PruebasController : ControllerBase
{
    [HttpGet("anonimo")]
    [AllowAnonymous]
    public IActionResult Anonimo() => Ok();

    [HttpGet("sin-atributo")]
    public IActionResult SinAtributo() => Ok();

    [HttpGet("sesion-cualquiera")]
    [Authorize(Policy = "SesionCualquiera")]
    public IActionResult SesionCualquiera() => Ok();

    [HttpGet("sesion-vigente")]
    [Authorize(Policy = "SesionConContrasenaVigente")]
    public IActionResult SesionVigente() => Ok();

    [HttpGet("opcion/" + OpcionesMenu.Catalogos)]
    [Authorize(Policy = "Opcion:" + OpcionesMenu.Catalogos)]
    public IActionResult OpcionCatalogos() => Ok();

    [HttpGet("opcion/" + OpcionesMenu.Operaciones)]
    [Authorize(Policy = "Opcion:" + OpcionesMenu.Operaciones)]
    public IActionResult OpcionOperaciones() => Ok();

    [HttpGet("opcion/" + OpcionesMenu.Reportes)]
    [Authorize(Policy = "Opcion:" + OpcionesMenu.Reportes)]
    public IActionResult OpcionReportes() => Ok();

    [HttpGet("opcion/" + OpcionesMenu.SeguridadUsuarios)]
    [Authorize(Policy = "Opcion:" + OpcionesMenu.SeguridadUsuarios)]
    public IActionResult OpcionSeguridadUsuarios() => Ok();

    [HttpGet("opcion/" + OpcionesMenu.SeguridadRoles)]
    [Authorize(Policy = "Opcion:" + OpcionesMenu.SeguridadRoles)]
    public IActionResult OpcionSeguridadRoles() => Ok();

    [HttpGet("error")]
    [AllowAnonymous]
    public IActionResult Error() => throw new InvalidOperationException("detalle interno secreto: tabla Usuarios");

    [HttpPost("cuerpo")]
    [AllowAnonymous]
    public IActionResult Cuerpo([FromBody] CuerpoPrueba cuerpo) => Ok(cuerpo);
}

public class CuerpoPrueba
{
    public string? Nombre { get; set; }

    public int Numero { get; set; }
}
