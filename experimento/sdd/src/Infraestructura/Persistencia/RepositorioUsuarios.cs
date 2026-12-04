using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Persistencia;

public class RepositorioUsuarios(SeguridadDbContext db) : IRepositorioUsuarios
{
    public Task<Usuario?> ObtenerPorIdAsync(Guid id) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> ObtenerConRolesAsync(Guid id) =>
        db.Usuarios
            .Include(u => u.Roles).ThenInclude(r => r.OpcionesAsignadas)
            .FirstOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> ObtenerConHistorialContrasenasAsync(Guid id) =>
        db.Usuarios
            .Include(u => u.HistorialContrasenas)
            .FirstOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> ObtenerPorNombreNormalizadoAsync(string nombreNormalizado) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuarioNormalizado == nombreNormalizado);

    public async Task AgregarAsync(Usuario usuario) => await db.Usuarios.AddAsync(usuario);

    public async Task<Pagina<Usuario>> ListarAsync(int pagina, int tamano)
    {
        var total = await db.Usuarios.CountAsync();
        var elementos = await db.Usuarios
            .Include(u => u.Roles)
            .OrderBy(u => u.NombreUsuarioNormalizado)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync();
        return new Pagina<Usuario>(elementos, pagina, tamano, total);
    }

    public async Task<IReadOnlyList<Usuario>> ListarActivosConRolesAsync() =>
        await db.Usuarios
            .Where(u => u.Activo)
            .Include(u => u.Roles).ThenInclude(r => r.OpcionesAsignadas)
            .ToListAsync();
}
