using Aplicacion.Abstracciones;
using Aplicacion.Comun;

namespace Aplicacion.Roles;

public class ListarRoles(IRepositorioRoles roles) : ICasoDeUso
{
    public async Task<Resultado<Pagina<RolDto>>> EjecutarAsync(int? pagina, int? tamano)
    {
        if (ParametrosPagina.Validar(pagina, tamano) is { } error)
        {
            return Resultado.Fallo<Pagina<RolDto>>(error);
        }

        var (paginaNormalizada, tamanoNormalizado) = ParametrosPagina.Normalizar(pagina, tamano);
        var resultado = await roles.ListarAsync(paginaNormalizada, tamanoNormalizado);
        return Resultado.Exito(resultado.Convertir(RolDto.Desde));
    }
}
