using Microsoft.Extensions.DependencyInjection;
using Seguridad.Aplicacion.Comun;
using Seguridad.Aplicacion.Menu;
using Seguridad.Aplicacion.Roles;
using Seguridad.Aplicacion.Sesiones;
using Seguridad.Aplicacion.Usuarios;

namespace Seguridad.Aplicacion;

public static class InyeccionDeDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios)
    {
        servicios.AddScoped<ServicioDeActor>();

        servicios.AddScoped<IniciarSesion>();
        servicios.AddScoped<CerrarSesion>();
        servicios.AddScoped<ValidarSesion>();
        servicios.AddScoped<CambiarContrasena>();
        servicios.AddScoped<ObtenerMenuDeUsuario>();

        servicios.AddScoped<CrearUsuario>();
        servicios.AddScoped<ObtenerUsuario>();
        servicios.AddScoped<ListarUsuarios>();
        servicios.AddScoped<EditarUsuario>();
        servicios.AddScoped<DesactivarUsuario>();
        servicios.AddScoped<ActivarUsuario>();
        servicios.AddScoped<AsignarRolesAUsuario>();

        servicios.AddScoped<CrearRol>();
        servicios.AddScoped<EditarRol>();
        servicios.AddScoped<ObtenerRol>();
        servicios.AddScoped<ListarRoles>();
        servicios.AddScoped<ListarOpcionesDeMenu>();

        return servicios;
    }
}
