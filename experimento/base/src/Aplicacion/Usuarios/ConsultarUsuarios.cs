using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Aplicacion.Usuarios;

public sealed class ObtenerUsuario(IRepositorioUsuarios usuarios)
{
    public async Task<UsuarioDto> EjecutarAsync(Guid id, CancellationToken cancelacion)
    {
        var usuario = await usuarios.ObtenerPorIdAsync(id, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");
        return usuario.ADto();
    }
}

public sealed class ListarUsuarios(IRepositorioUsuarios usuarios)
{
    public async Task<ResultadoPaginado<UsuarioDto>> EjecutarAsync(int pagina, int tamanoPagina, CancellationToken cancelacion)
    {
        Paginacion.Validar(pagina, tamanoPagina);
        var (elementos, total) = await usuarios.ListarAsync(pagina, tamanoPagina, cancelacion);
        return new ResultadoPaginado<UsuarioDto>([.. elementos.Select(u => u.ADto())], pagina, tamanoPagina, total);
    }
}
