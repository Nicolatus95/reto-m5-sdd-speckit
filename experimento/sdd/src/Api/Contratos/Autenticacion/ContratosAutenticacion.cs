namespace Api.Contratos.Autenticacion;

public sealed record SolicitudIniciarSesion(string? NombreUsuario, string? Contrasena);

public sealed record UsuarioSesion(Guid Id, string NombreUsuario, string NombreCompleto, bool DebeCambiarContrasena, bool ContrasenaCaducada);

public sealed record RespuestaIniciarSesion(
    string Token,
    string TipoToken,
    DateTime ExpiraAbsolutaUtc,
    int InactividadMinutos,
    UsuarioSesion Usuario);

public sealed record SolicitudCambiarContrasena(string? ContrasenaActual, string? ContrasenaNueva);
