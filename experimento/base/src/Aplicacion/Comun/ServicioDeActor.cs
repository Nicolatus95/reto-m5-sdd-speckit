using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Aplicacion.Comun;

public sealed class ServicioDeActor(IRepositorioUsuarios usuarios, TimeProvider reloj)
{
    public async Task<Usuario> ObtenerAsync(Actor actor, CancellationToken cancelacion)
    {
        var usuario = await usuarios.ObtenerPorIdAsync(actor.UsuarioId, cancelacion);
        return usuario is { Activo: true }
            ? usuario
            : throw new ExcepcionOperacionNoPermitida("El usuario en sesión no está activo.");
    }

    public IReadOnlySet<OpcionMenu> OpcionesPermitidas(Usuario quienActua) => quienActua.OpcionesPermitidas(reloj.GetUtcNow());
}

internal static class Paginacion
{
    public const int TamanoMaximo = 100;

    public static void Validar(int pagina, int tamanoPagina)
    {
        if (pagina < 1 || tamanoPagina < 1 || tamanoPagina > TamanoMaximo)
        {
            throw new ExcepcionDeValidacion($"La página debe ser ≥ 1 y el tamaño de página debe estar entre 1 y {TamanoMaximo}.");
        }
    }
}
