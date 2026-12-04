using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Dominio.Reglas;

namespace Aplicacion.Autenticacion;

public sealed record SesionAutenticada(Guid UsuarioId, Guid SesionId, string NombreUsuario,
    bool DebeCambiarContrasena,
    bool ContrasenaCaducada);

public class ValidarSesion(
    IRepositorioSesiones sesiones,
    IRepositorioUsuarios usuarios,
    IUnidadDeTrabajo unidad,
    IGeneradorTokens tokens,
    PoliticaSesion politica,
    PoliticaVigenciaContrasena politicaVigencia,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<SesionAutenticada>> EjecutarAsync(string token)
    {
        var sesion = await sesiones.ObtenerPorHashAsync(tokens.Hashear(token));
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (sesion is null
            || !politica.EsVigente(sesion.UltimaActividadUtc, sesion.ExpiraUtc, sesion.CerradaUtc, ahora))
        {
            return Resultado.Fallo<SesionAutenticada>(Error.NoAutenticado());
        }

        var usuario = await usuarios.ObtenerPorIdAsync(sesion.UsuarioId);
        if (usuario is null || !usuario.Activo)
        {
            return Resultado.Fallo<SesionAutenticada>(Error.NoAutenticado());
        }

        if (politica.DebeActualizarActividad(sesion.UltimaActividadUtc, ahora))
        {
            sesion.RegistrarActividad(ahora);
            await unidad.GuardarCambiosAsync();
        }

        return Resultado.Exito(new SesionAutenticada(
            usuario.Id,
            sesion.Id,
            usuario.NombreUsuario,
            usuario.TieneCambioPendiente(politicaVigencia, ahora),
            usuario.ContrasenaCaducada(politicaVigencia, ahora)));
    }
}
