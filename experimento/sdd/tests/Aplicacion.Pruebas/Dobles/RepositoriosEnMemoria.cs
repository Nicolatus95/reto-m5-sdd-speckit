using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Dobles;

public class RepositorioUsuariosEnMemoria(AlmacenEnMemoria almacen) : IRepositorioUsuarios
{
    public Task<Usuario?> ObtenerPorIdAsync(Guid id)
    {
        almacen.AsegurarBase();
        return Task.FromResult(almacen.Usuarios.FirstOrDefault(u => u.Id == id));
    }

    public Task<Usuario?> ObtenerConRolesAsync(Guid id) => ObtenerPorIdAsync(id);

    public Task<Usuario?> ObtenerConHistorialContrasenasAsync(Guid id) => ObtenerPorIdAsync(id);

    public Task<Usuario?> ObtenerPorNombreNormalizadoAsync(string nombreNormalizado)
    {
        almacen.AsegurarBase();
        return Task.FromResult(almacen.Usuarios.FirstOrDefault(u => u.NombreUsuarioNormalizado == nombreNormalizado));
    }

    public Task AgregarAsync(Usuario usuario)
    {
        almacen.Usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public Task<Pagina<Usuario>> ListarAsync(int pagina, int tamano)
    {
        var ordenados = almacen.Usuarios.OrderBy(u => u.NombreUsuarioNormalizado).ToList();
        var elementos = ordenados.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        return Task.FromResult(new Pagina<Usuario>(elementos, pagina, tamano, ordenados.Count));
    }

    public Task<IReadOnlyList<Usuario>> ListarActivosConRolesAsync() =>
        Task.FromResult<IReadOnlyList<Usuario>>(almacen.Usuarios.Where(u => u.Activo).ToList());
}

public class RepositorioRolesEnMemoria(AlmacenEnMemoria almacen) : IRepositorioRoles
{
    public Task<Rol?> ObtenerPorIdAsync(Guid id) =>
        Task.FromResult(almacen.Roles.FirstOrDefault(r => r.Id == id));

    public Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids) =>
        Task.FromResult<IReadOnlyList<Rol>>(almacen.Roles.Where(r => ids.Contains(r.Id)).ToList());

    public Task<bool> ExistePorNombreNormalizadoAsync(string nombreNormalizado, Guid? excluyendoId) =>
        Task.FromResult(almacen.Roles.Any(r => r.NombreNormalizado == nombreNormalizado && r.Id != excluyendoId));

    public Task AgregarAsync(Rol rol)
    {
        almacen.Roles.Add(rol);
        return Task.CompletedTask;
    }

    public Task<Pagina<Rol>> ListarAsync(int pagina, int tamano)
    {
        var ordenados = almacen.Roles.OrderBy(r => r.NombreNormalizado).ToList();
        var elementos = ordenados.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        return Task.FromResult(new Pagina<Rol>(elementos, pagina, tamano, ordenados.Count));
    }
}

public class RepositorioSesionesEnMemoria(AlmacenEnMemoria almacen) : IRepositorioSesiones
{
    public Task AgregarAsync(Sesion sesion)
    {
        almacen.Sesiones.Add(sesion);
        return Task.CompletedTask;
    }

    public Task<Sesion?> ObtenerPorIdAsync(Guid id)
    {
        almacen.AsegurarBase();
        return Task.FromResult(almacen.Sesiones.FirstOrDefault(s => s.Id == id));
    }

    public Task<Sesion?> ObtenerPorHashAsync(string hashToken)
    {
        almacen.AsegurarBase();
        return Task.FromResult(almacen.Sesiones.FirstOrDefault(s => s.HashToken == hashToken));
    }

    public Task CerrarTodasDeUsuarioAsync(Guid usuarioId, MotivoCierreSesion motivo, DateTime ahoraUtc, Guid? exceptoSesionId = null)
    {
        foreach (var sesion in almacen.Sesiones.Where(s => s.UsuarioId == usuarioId && s.Id != exceptoSesionId))
        {
            sesion.Cerrar(motivo, ahoraUtc);
        }

        return Task.CompletedTask;
    }
}

public class RepositorioEventosEnMemoria(AlmacenEnMemoria almacen) : IRepositorioEventosSeguridad
{
    public Task AgregarAsync(EventoSeguridad evento)
    {
        almacen.Eventos.Add(evento);
        return Task.CompletedTask;
    }
}
