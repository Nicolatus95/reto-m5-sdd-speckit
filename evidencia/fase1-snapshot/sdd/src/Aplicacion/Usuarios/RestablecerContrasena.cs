using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Usuarios;

public class RestablecerContrasena(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IUnidadDeTrabajo unidad,
    IHasheadorContrasena hasheador,
    PoliticaContrasena politicaContrasena,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado> EjecutarAsync(Guid usuarioId, string? contrasenaTemporal, Actor actor)
    {
        if (string.IsNullOrEmpty(contrasenaTemporal))
        {
            return Resultado.Fallo(Error.Validacion("contrasenaTemporal", "La contraseña temporal es obligatoria."));
        }

        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId);
        if (usuario is null)
        {
            return Resultado.Fallo(Error.NoEncontrado("El usuario no existe."));
        }

        var problemas = politicaContrasena.Validar(contrasenaTemporal, usuario.NombreUsuario);
        if (problemas.Count > 0)
        {
            return Resultado.Fallo(Error.Validacion("contrasenaTemporal", problemas.ToArray()));
        }

        usuario.EstablecerContrasena(hasheador.Hashear(contrasenaTemporal), exigirCambio: true);
        await sesiones.CerrarTodasDeUsuarioAsync(
            usuario.Id, MotivoCierreSesion.ContrasenaRestablecida, reloj.GetUtcNow().UtcDateTime);
        await registro.RegistrarAsync(
            actor.UsuarioId,
            actor.NombreUsuario,
            AccionSeguridad.RestablecimientoContrasena,
            ResultadoSeguridad.Exitoso,
            usuario.Id,
            $"usuario '{usuario.NombreUsuario}'");
        return await unidad.GuardarCambiosAsync();
    }
}
