using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Sesiones;

public sealed record ComandoCambiarContrasena(string ContrasenaActual, string ContrasenaNueva);

public sealed class CambiarContrasena(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IHasheadorContrasena hasheador,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    TimeProvider reloj)
{
    public async Task EjecutarAsync(Actor actor, ComandoCambiarContrasena comando, CancellationToken cancelacion)
    {
        var ahora = reloj.GetUtcNow();
        var usuario = await usuarios.ObtenerPorIdAsync(actor.UsuarioId, cancelacion)
            ?? throw new ExcepcionNoEncontrado("El usuario no existe.");

        if (usuario.EstaBloqueado(ahora))
        {
            throw new ExcepcionOperacionNoPermitida("La cuenta está bloqueada temporalmente por intentos fallidos.");
        }

        if (hasheador.Verificar(usuario.HashContrasena, comando.ContrasenaActual) == ResultadoVerificacionContrasena.Incorrecta)
        {
            usuario.RegistrarIntentoFallido(ahora);
            auditoria.Registrar(TipoEventoAuditoria.CambioContrasenaFallido, usuario.Id, usuario.NombreUsuario, null, actor.DireccionIp);
            await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
            throw new ExcepcionDeValidacion("La contraseña actual es incorrecta.");
        }

        PoliticaDeContrasena.Validar(comando.ContrasenaNueva, usuario.NombreUsuario);
        if (usuario.HashesNoReutilizables().Any(hash => hasheador.Verificar(hash, comando.ContrasenaNueva) != ResultadoVerificacionContrasena.Incorrecta))
        {
            throw new ExcepcionDeValidacion(
                $"La contraseña nueva no puede coincidir con ninguna de las últimas {PoliticaDeHistorialDeContrasenas.Recordadas} contraseñas usadas.");
        }

        usuario.CambiarContrasena(hasheador.Hashear(comando.ContrasenaNueva), ahora);
        usuario.RegistrarAccesoExitoso(ahora);
        await RevocarOtrasSesionesAsync(actor, ahora, cancelacion);

        auditoria.Registrar(TipoEventoAuditoria.CambioContrasena, usuario.Id, usuario.NombreUsuario, null, actor.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
    }

    private async Task RevocarOtrasSesionesAsync(Actor actor, DateTimeOffset ahora, CancellationToken cancelacion)
    {
        var vigentes = await sesiones.ObtenerVigentesDeUsuarioAsync(actor.UsuarioId, ahora, cancelacion);
        foreach (var sesion in vigentes.Where(s => s.Id != actor.SesionId))
        {
            sesion.Revocar(ahora);
        }
    }
}
