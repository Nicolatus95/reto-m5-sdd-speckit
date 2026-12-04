using Aplicacion.Abstracciones;
using Aplicacion.Comun;

namespace Aplicacion.Usuarios;

public class ListarUsuarios(IRepositorioUsuarios usuarios, TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<Pagina<UsuarioDto>>> EjecutarAsync(int? pagina, int? tamano)
    {
        if (ParametrosPagina.Validar(pagina, tamano) is { } error)
        {
            return Resultado.Fallo<Pagina<UsuarioDto>>(error);
        }

        var (paginaNormalizada, tamanoNormalizado) = ParametrosPagina.Normalizar(pagina, tamano);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await usuarios.ListarAsync(paginaNormalizada, tamanoNormalizado);
        return Resultado.Exito(resultado.Convertir(u => UsuarioDto.Desde(u, ahora)));
    }
}
