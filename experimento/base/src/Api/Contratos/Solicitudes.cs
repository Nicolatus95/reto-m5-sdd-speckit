using System.ComponentModel.DataAnnotations;

namespace Seguridad.Api.Contratos;

public sealed record SolicitudInicioSesion(
    [Required, StringLength(100)] string NombreUsuario,
    [Required, StringLength(256)] string Contrasena);

public sealed record SolicitudCambioContrasena(
    [Required, StringLength(256)] string ContrasenaActual,
    [Required, StringLength(256)] string ContrasenaNueva);

public sealed record SolicitudCrearUsuario(
    [Required, StringLength(100)] string NombreUsuario,
    [Required, StringLength(150)] string NombreCompleto,
    [Required, StringLength(256)] string ContrasenaTemporal,
    [Required, MaxLength(100)] Guid[] RolesIds);

public sealed record SolicitudEditarUsuario(
    [Required, StringLength(150)] string NombreCompleto);

public sealed record SolicitudAsignarRoles(
    [Required, MaxLength(100)] Guid[] RolesIds);

public sealed record SolicitudGuardarRol(
    [Required, StringLength(100)] string Nombre,
    [StringLength(300)] string? Descripcion,
    [Required, MaxLength(50)] string[] Opciones);
