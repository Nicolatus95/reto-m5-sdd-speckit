using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Auditoria;

public class RegistrarEventoSeguridad(IRepositorioEventosSeguridad eventos, TimeProvider reloj) : ICasoDeUso
{
    public Task RegistrarAsync(
        Guid? actorUsuarioId,
        string? actorNombreUsuario,
        AccionSeguridad accion,
        ResultadoSeguridad resultado,
        Guid? objetivoId = null,
        string? detalle = null) =>
        eventos.AgregarAsync(EventoSeguridad.Crear(
            reloj.GetUtcNow().UtcDateTime,
            actorUsuarioId,
            actorNombreUsuario,
            accion,
            resultado,
            objetivoId,
            detalle));
}
