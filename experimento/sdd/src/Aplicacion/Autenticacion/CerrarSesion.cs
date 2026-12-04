using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Autenticacion;

public class CerrarSesion(
    IRepositorioSesiones sesiones,
    IUnidadDeTrabajo unidad,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado> EjecutarAsync(Guid sesionId, Guid usuarioId, string? nombreUsuario)
    {
        var sesion = await sesiones.ObtenerPorIdAsync(sesionId);
        if (sesion is null || sesion.UsuarioId != usuarioId)
        {
            return Resultado.Fallo(Error.NoAutenticado());
        }

        sesion.Cerrar(MotivoCierreSesion.CierreVoluntario, reloj.GetUtcNow().UtcDateTime);
        await registro.RegistrarAsync(
            usuarioId, nombreUsuario, AccionSeguridad.CierreSesion, ResultadoSeguridad.Exitoso, sesion.Id);
        return await unidad.GuardarCambiosAsync();
    }
}
