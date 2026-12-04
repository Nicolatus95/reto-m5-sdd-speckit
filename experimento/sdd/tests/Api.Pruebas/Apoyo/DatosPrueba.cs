using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Pruebas.Apoyo;

public sealed record UsuarioConSesion(Guid UsuarioId, string NombreUsuario, string Token, Guid SesionId);

public class DatosPrueba(FabricaApi fabrica)
{
    public const string ContrasenaPorDefecto = "Zx9!kQm2#Lp7";

    private static DateTime Ahora(FabricaApi fabrica) => fabrica.Reloj.GetUtcNow().UtcDateTime;

    public async Task<Rol> CrearRolAsync(string nombre, params string[] opciones) =>
        await EjecutarAsync(async db =>
        {
            var rol = Rol.Crear(nombre, opciones);
            db.Roles.Add(rol);
            await db.SaveChangesAsync();
            return rol;
        });

    public async Task<Guid> CrearUsuarioAsync(
        string nombreUsuario,
        string contrasena = ContrasenaPorDefecto,
        bool activo = true,
        bool debeCambiarContrasena = false,
        DateTime? contrasenaCambiadaUtc = null,
        params Guid[] rolesIds) =>
        await EjecutarAsync(async (db, proveedor) =>
        {
            var hash = proveedor.GetRequiredService<IHasheadorContrasena>().Hashear(contrasena);
            var usuario = Usuario.Crear(
                nombreUsuario, nombreUsuario, hash, debeCambiarContrasena, contrasenaCambiadaUtc ?? Ahora(fabrica));
            usuario.AsignarRoles(await db.Roles.Where(r => rolesIds.Contains(r.Id)).ToListAsync());
            if (!activo)
            {
                usuario.Desactivar();
            }

            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            return usuario.Id;
        });

    /// <summary>Crea un usuario con un rol que da exactamente las opciones indicadas y una sesión abierta.</summary>
    public async Task<UsuarioConSesion> CrearUsuarioConOpcionesAsync(string nombreUsuario, params string[] opciones)
    {
        var rol = await CrearRolAsync($"Rol de {nombreUsuario}", opciones.Length == 0 ? [Dominio.Constantes.OpcionesMenu.Reportes] : opciones);
        var id = await CrearUsuarioAsync(nombreUsuario, rolesIds: [rol.Id]);
        return await CrearSesionAsync(id);
    }

    public async Task<UsuarioConSesion> CrearSesionAsync(Guid usuarioId) =>
        await EjecutarAsync(async (db, proveedor) =>
        {
            var usuario = await db.Usuarios.SingleAsync(u => u.Id == usuarioId);
            var (token, hash) = proveedor.GetRequiredService<IGeneradorTokens>().Generar();
            var ahora = Ahora(fabrica);
            var sesion = Sesion.Abrir(
                usuarioId,
                hash,
                ahora,
                proveedor.GetRequiredService<PoliticaSesion>().CalcularExpiracion(ahora));
            db.Sesiones.Add(sesion);
            await db.SaveChangesAsync();
            return new UsuarioConSesion(usuarioId, usuario.NombreUsuario, token, sesion.Id);
        });

    public async Task ResolverCambioPendienteDelAdministradorAsync() =>
        await EjecutarAsync(async (db, _) =>
        {
            var admin = await db.Usuarios.SingleAsync(u => u.NombreUsuarioNormalizado == "ADMIN");
            admin.EstablecerContrasena(admin.HashContrasena, exigirCambio: false, Ahora(fabrica), new PoliticaHistorialContrasena(1));
            await db.SaveChangesAsync();
            return 0;
        });

    /// <summary>Fija la fecha de la contraseña de un usuario existente, conservando su hash y su indicador de cambio.</summary>
    public async Task FecharContrasenaAsync(Guid usuarioId, DateTime contrasenaCambiadaUtc) =>
        await EjecutarAsync(async db =>
        {
            var usuario = await db.Usuarios.SingleAsync(u => u.Id == usuarioId);
            usuario.EstablecerContrasena(
                usuario.HashContrasena, usuario.DebeCambiarContrasena, contrasenaCambiadaUtc, new PoliticaHistorialContrasena(1));
            await db.SaveChangesAsync();
            return 0;
        });

    public async Task<UsuarioConSesion> CrearSesionDeAdministradorAsync(bool resolverCambioPendiente = true)
    {
        if (resolverCambioPendiente)
        {
            await ResolverCambioPendienteDelAdministradorAsync();
        }

        var id = await EjecutarAsync(async db =>
            (await db.Usuarios.SingleAsync(u => u.NombreUsuarioNormalizado == "ADMIN")).Id);
        return await CrearSesionAsync(id);
    }

    public Task<List<EventoSeguridad>> LeerEventosAsync() =>
        EjecutarAsync(db => db.EventosSeguridad.OrderBy(e => e.FechaUtc).ToListAsync());

    public Task<T> EjecutarAsync<T>(Func<SeguridadDbContext, Task<T>> accion) =>
        EjecutarAsync((db, _) => accion(db));

    public async Task<T> EjecutarAsync<T>(Func<SeguridadDbContext, IServiceProvider, Task<T>> accion)
    {
        await using var alcance = fabrica.Services.CreateAsyncScope();
        return await accion(alcance.ServiceProvider.GetRequiredService<SeguridadDbContext>(), alcance.ServiceProvider);
    }
}
