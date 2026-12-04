using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Abstracciones;

public interface IRepositorioUsuarios
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id);

    Task<Usuario?> ObtenerConRolesAsync(Guid id);

    Task<Usuario?> ObtenerConHistorialContrasenasAsync(Guid id);

    Task<Usuario?> ObtenerPorNombreNormalizadoAsync(string nombreNormalizado);

    Task AgregarAsync(Usuario usuario);

    Task<Pagina<Usuario>> ListarAsync(int pagina, int tamano);

    Task<IReadOnlyList<Usuario>> ListarActivosConRolesAsync();
}
