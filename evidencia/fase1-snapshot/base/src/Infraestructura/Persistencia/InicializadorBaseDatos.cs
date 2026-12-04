using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Infraestructura.Persistencia;

public sealed class OpcionesAdministradorInicial
{
    public const string Seccion = "Seguridad:AdministradorInicial";

    [Required]
    public string NombreUsuario { get; set; } = "admin";

    [Required]
    public string NombreCompleto { get; set; } = "Administrador del sistema";

    public string? Contrasena { get; set; }
}

public sealed class OpcionesBaseDatos
{
    public const string Seccion = "BaseDatos";

    public bool InicializarAlIniciar { get; set; } = true;
}

public sealed class InicializadorBaseDatos(
    ContextoSeguridad contexto,
    IHasheadorContrasena hasheador,
    IOptions<OpcionesAdministradorInicial> opcionesAdministrador,
    TimeProvider reloj,
    ILogger<InicializadorBaseDatos> bitacora)
{
    public async Task InicializarAsync(CancellationToken cancelacion)
    {
        await contexto.Database.MigrateAsync(cancelacion);
        await SembrarAsync(cancelacion);
    }

    public async Task SembrarAsync(CancellationToken cancelacion)
    {
        var rolAdministrador = await contexto.Roles.FirstOrDefaultAsync(r => r.Nombre == Rol.NombreAdministrador, cancelacion);
        if (rolAdministrador is null)
        {
            rolAdministrador = Rol.CrearAdministrador();
            contexto.Roles.Add(rolAdministrador);
        }
        else
        {
            rolAdministrador.SincronizarOpcionesDelAdministrador();
        }

        var opciones = opcionesAdministrador.Value;
        var nombreUsuario = ReglasDeNombreUsuario.Normalizar(opciones.NombreUsuario);
        var existe = await contexto.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario, cancelacion);
        if (!existe)
        {
            CrearAdministrador(nombreUsuario, opciones, rolAdministrador);
            bitacora.LogInformation("Se creó el usuario administrador inicial '{NombreUsuario}'.", nombreUsuario);
        }

        await contexto.SaveChangesAsync(cancelacion);
    }

    private void CrearAdministrador(string nombreUsuario, OpcionesAdministradorInicial opciones, Rol rolAdministrador)
    {
        if (string.IsNullOrWhiteSpace(opciones.Contrasena))
        {
            throw new InvalidOperationException(
                $"No existe el usuario administrador inicial; defina '{OpcionesAdministradorInicial.Seccion}:Contrasena' " +
                "(variable de entorno o secretos de usuario) para crearlo.");
        }

        try
        {
            PoliticaDeContrasena.Validar(opciones.Contrasena, nombreUsuario);
        }
        catch (ExcepcionDeValidacion ex)
        {
            throw new InvalidOperationException(
                $"La contraseña del administrador inicial no cumple la política: {string.Join(" ", ex.Detalles)}", ex);
        }

        var administrador = Usuario.Crear(
            nombreUsuario,
            opciones.NombreCompleto,
            hasheador.Hashear(opciones.Contrasena),
            reloj.GetUtcNow());
        administrador.AsignarRoles([rolAdministrador]);
        contexto.Usuarios.Add(administrador);
    }
}
