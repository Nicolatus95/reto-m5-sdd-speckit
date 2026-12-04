using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Constantes;
using Dominio.Reglas;

namespace Aplicacion.Menu;

public sealed record OpcionPermitida(string Codigo, string Nombre);

public class ObtenerMenuDeUsuario(IRepositorioUsuarios usuarios) : ICasoDeUso
{
    /// <summary>Calcula las opciones permitidas con los roles vigentes en este momento (sin caché).</summary>
    public async Task<Resultado<IReadOnlyList<OpcionPermitida>>> EjecutarAsync(Guid usuarioId)
    {
        var usuario = await usuarios.ObtenerConRolesAsync(usuarioId);
        if (usuario is not { Activo: true })
        {
            return Resultado.Fallo<IReadOnlyList<OpcionPermitida>>(Error.NoAutenticado());
        }

        var permitidas = CalculoPermisos.Calcular(usuario.Roles).ToHashSet();
        IReadOnlyList<OpcionPermitida> menu = OpcionesMenu.Todas
            .Where(permitidas.Contains)
            .Select(codigo => new OpcionPermitida(codigo, OpcionesMenu.Nombres[codigo]))
            .ToList();
        return Resultado.Exito(menu);
    }
}
