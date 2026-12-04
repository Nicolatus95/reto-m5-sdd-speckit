using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Abstracciones;

public interface IRepositorioUsuarios
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion);
    Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion);
    Task<bool> ExisteNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion);
    Task<(IReadOnlyList<Usuario> Elementos, int Total)> ListarAsync(int pagina, int tamanoPagina, CancellationToken cancelacion);
    void Agregar(Usuario usuario);
}

public interface IRepositorioRoles
{
    Task<Rol?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion);
    Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancelacion);
    Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId, CancellationToken cancelacion);
    Task<IReadOnlyList<Rol>> ListarAsync(CancellationToken cancelacion);
    void Agregar(Rol rol);
}

public interface IRepositorioSesiones
{
    Task<Sesion?> ObtenerPorIdAsync(Guid id, CancellationToken cancelacion);
    Task<IReadOnlyList<Sesion>> ObtenerVigentesDeUsuarioAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken cancelacion);
    void Agregar(Sesion sesion);
}

public interface IRegistroAuditoria
{
    void Registrar(TipoEventoAuditoria tipo, Guid? actorId, string? nombreUsuarioActor, string? detalle, string? direccionIp);
}

public interface IUnidadDeTrabajo
{
    Task GuardarCambiosAsync(CancellationToken cancelacion);
}
