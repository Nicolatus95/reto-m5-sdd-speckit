using Aplicacion.Abstracciones;
using Aplicacion.Comun;

namespace Aplicacion.Roles;

public class ConsultarRol(IRepositorioRoles roles) : ICasoDeUso
{
    public async Task<Resultado<RolDto>> EjecutarAsync(Guid id)
    {
        var rol = await roles.ObtenerPorIdAsync(id);
        return rol is null
            ? Resultado.Fallo<RolDto>(Error.NoEncontrado("El rol no existe."))
            : Resultado.Exito(RolDto.Desde(rol));
    }
}
