using Aplicacion.Abstracciones;
using Aplicacion.Comun;

namespace Aplicacion.Usuarios;

public class ConsultarUsuario(IRepositorioUsuarios usuarios, TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<UsuarioDto>> EjecutarAsync(Guid id)
    {
        var usuario = await usuarios.ObtenerConRolesAsync(id);
        return usuario is null
            ? Resultado.Fallo<UsuarioDto>(Error.NoEncontrado("El usuario no existe."))
            : Resultado.Exito(UsuarioDto.Desde(usuario, reloj.GetUtcNow().UtcDateTime));
    }
}
