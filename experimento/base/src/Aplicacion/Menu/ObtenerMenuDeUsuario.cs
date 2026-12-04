using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Menu;

public sealed class ObtenerMenuDeUsuario(IRepositorioUsuarios usuarios, TimeProvider reloj)
{
    public async Task<IReadOnlyList<string>> EjecutarAsync(Guid usuarioId, CancellationToken cancelacion)
    {
        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId, cancelacion);
        return usuario is null ? [] : [.. usuario.OpcionesPermitidas(reloj.GetUtcNow()).Order().Select(o => o.Codigo())];
    }
}
