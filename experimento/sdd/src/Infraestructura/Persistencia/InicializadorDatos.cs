using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Persistencia;

public class InicializadorDatos(
    SeguridadDbContext db,
    IHasheadorContrasena hasheador,
    OpcionesSeguridad opciones,
    TimeProvider reloj)
{
    private const string NombreRolAdministrador = "Administrador";

    public async Task EjecutarAsync()
    {
        var inicial = opciones.AdministradorInicial;
        var normalizado = ReglaNombreUsuario.Normalizar(inicial.NombreUsuario);
        var rol = await db.Roles.Include(r => r.OpcionesAsignadas)
            .FirstOrDefaultAsync(r => r.NombreNormalizado == Rol.NormalizarNombre(NombreRolAdministrador));
        if (rol is null)
        {
            rol = Rol.Crear(NombreRolAdministrador, OpcionesMenu.Todas);
            await db.Roles.AddAsync(rol);
        }

        if (!await db.Usuarios.AnyAsync(u => u.NombreUsuarioNormalizado == normalizado))
        {
            var administrador = Usuario.Crear(
                inicial.NombreUsuario,
                inicial.NombreCompleto,
                hasheador.Hashear(ValidarContrasenaInicial(inicial)),
                debeCambiarContrasena: true,
                reloj.GetUtcNow().UtcDateTime);
            administrador.AsignarRoles([rol]);
            await db.Usuarios.AddAsync(administrador);
        }

        await db.SaveChangesAsync();
    }

    private string ValidarContrasenaInicial(OpcionesAdministradorInicial inicial)
    {
        if (string.IsNullOrWhiteSpace(inicial.Contrasena))
        {
            throw new InvalidOperationException(
                "No existe el usuario administrador y falta la contraseña inicial: configure "
                + "'Seguridad:AdministradorInicial:Contrasena' (variable de entorno o user-secrets).");
        }

        var errores = opciones.CrearPoliticaContrasena().Validar(inicial.Contrasena, inicial.NombreUsuario);
        if (errores.Count > 0)
        {
            throw new InvalidOperationException(
                "La contraseña inicial del administrador no cumple la política: " + string.Join(" ", errores));
        }

        return inicial.Contrasena;
    }
}
