using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Seguridad.Aplicacion.Comun;

namespace Seguridad.Api.Configuracion;

public static class ClaimsDeSesion
{
    public static bool TryObtenerIdentificadores(ClaimsPrincipal usuario, out Guid usuarioId, out Guid sesionId)
    {
        usuarioId = default;
        sesionId = default;
        return Guid.TryParse(usuario.FindFirstValue(JwtRegisteredClaimNames.Sub), out usuarioId)
            && Guid.TryParse(usuario.FindFirstValue(JwtRegisteredClaimNames.Jti), out sesionId);
    }

    public static Actor ObtenerActor(this ControllerBase controlador)
    {
        if (!TryObtenerIdentificadores(controlador.User, out var usuarioId, out var sesionId))
        {
            throw new InvalidOperationException("La solicitud autenticada no contiene los identificadores de sesión.");
        }

        return new Actor(usuarioId, sesionId, controlador.HttpContext.Connection.RemoteIpAddress?.ToString());
    }
}
