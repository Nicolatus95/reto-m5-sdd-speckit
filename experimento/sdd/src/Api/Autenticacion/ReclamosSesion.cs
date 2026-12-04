using System.Security.Claims;

namespace Api.Autenticacion;

public static class ReclamosSesion
{
    public const string Esquema = "TokenOpaco";
    public const string SesionId = "sesion_id";
    public const string DebeCambiarContrasena = "debe_cambiar_contrasena";
    public const string ContrasenaCaducada = "contrasena_caducada";

    public static Guid? ObtenerUsuarioId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static Guid? ObtenerSesionId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(SesionId), out var id) ? id : null;

    public static string? ObtenerNombreUsuario(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.Name);

    public static bool TieneCambioDeContrasenaPendiente(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(DebeCambiarContrasena) == "true";

    public static bool TieneContrasenaCaducada(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ContrasenaCaducada) == "true";
}

public static class ExtensionesActor
{
    public static Aplicacion.Comun.Actor ComoActor(this System.Security.Claims.ClaimsPrincipal principal) =>
        new(principal.ObtenerUsuarioId() ?? Guid.Empty, principal.ObtenerNombreUsuario());
}
