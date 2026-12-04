using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Persistencia;

public class RepositorioRoles(SeguridadDbContext db) : IRepositorioRoles
{
    public Task<Rol?> ObtenerPorIdAsync(Guid id) =>
        db.Roles.Include(r => r.OpcionesAsignadas).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids) =>
        await db.Roles.Include(r => r.OpcionesAsignadas).Where(r => ids.Contains(r.Id)).ToListAsync();

    public Task<bool> ExistePorNombreNormalizadoAsync(string nombreNormalizado, Guid? excluyendoId) =>
        db.Roles.AnyAsync(r => r.NombreNormalizado == nombreNormalizado && r.Id != excluyendoId);

    public async Task AgregarAsync(Rol rol) => await db.Roles.AddAsync(rol);

    public async Task<Pagina<Rol>> ListarAsync(int pagina, int tamano)
    {
        var total = await db.Roles.CountAsync();
        var elementos = await db.Roles
            .Include(r => r.OpcionesAsignadas)
            .OrderBy(r => r.NombreNormalizado)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync();
        return new Pagina<Rol>(elementos, pagina, tamano, total);
    }
}
