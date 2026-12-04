using Aplicacion.Abstracciones;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Persistencia;

public class RepositorioSesiones(SeguridadDbContext db) : IRepositorioSesiones
{
    public async Task AgregarAsync(Sesion sesion) => await db.Sesiones.AddAsync(sesion);

    public Task<Sesion?> ObtenerPorIdAsync(Guid id) =>
        db.Sesiones.FirstOrDefaultAsync(s => s.Id == id);

    public Task<Sesion?> ObtenerPorHashAsync(string hashToken) =>
        db.Sesiones.FirstOrDefaultAsync(s => s.HashToken == hashToken);

    public async Task CerrarTodasDeUsuarioAsync(Guid usuarioId, MotivoCierreSesion motivo, DateTime ahoraUtc, Guid? exceptoSesionId = null)
    {
        var abiertas = await db.Sesiones
            .Where(s => s.UsuarioId == usuarioId && s.CerradaUtc == null && s.Id != exceptoSesionId)
            .ToListAsync();
        foreach (var sesion in abiertas)
        {
            sesion.Cerrar(motivo, ahoraUtc);
        }
    }
}

public class RepositorioEventosSeguridad(SeguridadDbContext db) : IRepositorioEventosSeguridad
{
    public async Task AgregarAsync(EventoSeguridad evento) => await db.EventosSeguridad.AddAsync(evento);
}
