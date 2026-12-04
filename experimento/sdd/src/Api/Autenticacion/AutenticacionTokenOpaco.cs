using System.Security.Claims;
using System.Text.Encodings.Web;
using Aplicacion.Autenticacion;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Api.Autenticacion;

public class AutenticacionTokenOpaco(
    IOptionsMonitor<AuthenticationSchemeOptions> opciones,
    ILoggerFactory registro,
    UrlEncoder codificador)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, registro, codificador)
{
    private const string Prefijo = "Bearer ";
    private const int LongitudMaximaToken = 128;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var cabecera = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(cabecera))
        {
            return AuthenticateResult.NoResult();
        }

        if (!cabecera.StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Esquema de autorización no admitido.");
        }

        var token = cabecera[Prefijo.Length..].Trim();
        if (token.Length is 0 or > LongitudMaximaToken)
        {
            return AuthenticateResult.Fail("Token no válido.");
        }

        var resultado = await Context.RequestServices.GetRequiredService<ValidarSesion>().EjecutarAsync(token);
        if (!resultado.EsExitoso)
        {
            return AuthenticateResult.Fail("Sesión no válida.");
        }

        var sesion = resultado.Valor;
        var identidad = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, sesion.UsuarioId.ToString()),
                new Claim(ClaimTypes.Name, sesion.NombreUsuario),
                new Claim(ReclamosSesion.SesionId, sesion.SesionId.ToString()),
                new Claim(ReclamosSesion.DebeCambiarContrasena, sesion.DebeCambiarContrasena ? "true" : "false"),
                new Claim(ReclamosSesion.ContrasenaCaducada, sesion.ContrasenaCaducada ? "true" : "false"),
            ],
            Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Scheme.Name));
    }
}
