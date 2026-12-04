namespace Seguridad.Aplicacion.Comun;

public sealed record Actor(Guid UsuarioId, Guid SesionId, string? DireccionIp);
