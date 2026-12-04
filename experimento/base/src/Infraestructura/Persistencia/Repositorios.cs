using Microsoft.EntityFrameworkCore;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Infraestructura.Persistencia;

internal sealed class RepositorioUsuarios(ContextoSeguridad contexto) : IRepositorioUsuarios
{
    public Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        contexto.Usuarios.Include(u => u.Roles).Include(u => u.Historial).FirstOrDefaultAsync(u => u.Id == id, cancelacion);

    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion) =>
        contexto.Usuarios.Include(u => u.Roles).Include(u => u.Historial).FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuarioNormalizado, cancelacion);

    public Task<bool> ExisteNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion) =>
        contexto.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuarioNormalizado, cancelacion);

    public async Task<(IReadOnlyList<Usuario> Elementos, int Total)> ListarAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancelacion)
    {
        var total = await contexto.Usuarios.CountAsync(cancelacion);
        var elementos = await contexto.Usuarios
            .Include(u => u.Roles)
            .OrderBy(u => u.NombreUsuario)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancelacion);
        return (elementos, total);
    }

    public void Agregar(Usuario usuario) => contexto.Usuarios.Add(usuario);
}

internal sealed class RepositorioRoles(ContextoSeguridad contexto) : IRepositorioRoles
{
    public Task<Rol?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        contexto.Roles.FirstOrDefaultAsync(r => r.Id == id, cancelacion);

    public async Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancelacion)
    {
        var distintos = ids.Distinct().ToList();
        return await contexto.Roles.Where(r => distintos.Contains(r.Id)).ToListAsync(cancelacion);
    }

    public Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId, CancellationToken cancelacion)
    {
        var nombreMinusculas = nombre.ToLower();
        return contexto.Roles.AnyAsync(r => r.Nombre.ToLower() == nombreMinusculas && r.Id != excluyendoId, cancelacion);
    }

    public async Task<IReadOnlyList<Rol>> ListarAsync(CancellationToken cancelacion) =>
        await contexto.Roles.OrderBy(r => r.Nombre).ToListAsync(cancelacion);

    public void Agregar(Rol rol) => contexto.Roles.Add(rol);
}

internal sealed class RepositorioSesiones(ContextoSeguridad contexto) : IRepositorioSesiones
{
    public Task<Sesion?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        contexto.Sesiones.FirstOrDefaultAsync(s => s.Id == id, cancelacion);

    public async Task<IReadOnlyList<Sesion>> ObtenerVigentesDeUsuarioAsync(
        Guid usuarioId,
        DateTimeOffset ahora,
        CancellationToken cancelacion)
    {
        var sinRevocar = await contexto.Sesiones
            .Where(s => s.UsuarioId == usuarioId && s.RevocadaEn == null)
            .ToListAsync(cancelacion);
        return [.. sinRevocar.Where(s => s.EstaVigente(ahora))];
    }

    public void Agregar(Sesion sesion) => contexto.Sesiones.Add(sesion);
}

internal sealed class RegistroAuditoriaEf(ContextoSeguridad contexto, TimeProvider reloj) : IRegistroAuditoria
{
    public void Registrar(TipoEventoAuditoria tipo, Guid? actorId, string? nombreUsuarioActor, string? detalle, string? direccionIp) =>
        contexto.Auditoria.Add(EventoAuditoria.Registrar(reloj.GetUtcNow(), tipo, actorId, nombreUsuarioActor, detalle, direccionIp));
}
