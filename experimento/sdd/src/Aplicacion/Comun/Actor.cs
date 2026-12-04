namespace Aplicacion.Comun;

/// <summary>Usuario en sesión que ejecuta una operación; se usa para la auditoría y las reglas de autorreferencia.</summary>
public sealed record Actor(Guid UsuarioId, string? NombreUsuario);
