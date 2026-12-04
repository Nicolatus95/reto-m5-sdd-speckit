using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Abstracciones;

public interface IRepositorioRoles
{
    Task<Rol?> ObtenerPorIdAsync(Guid id);

    Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids);

    Task<bool> ExistePorNombreNormalizadoAsync(string nombreNormalizado, Guid? excluyendoId);

    Task AgregarAsync(Rol rol);

    Task<Pagina<Rol>> ListarAsync(int pagina, int tamano);
}
