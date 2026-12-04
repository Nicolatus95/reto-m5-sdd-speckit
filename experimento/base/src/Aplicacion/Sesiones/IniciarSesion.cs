using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Sesiones;

public sealed record ComandoIniciarSesion(string NombreUsuario, string Contrasena, string? DireccionIp);

public sealed record ResultadoInicioSesion(
    string Token,
    DateTimeOffset ExpiraEn,
    Guid UsuarioId,
    string NombreUsuario,
    string NombreCompleto,
    bool RequiereCambioContrasena);

public sealed class IniciarSesion(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IHasheadorContrasena hasheador,
    IEmisorTokens emisorTokens,
    IRegistroAuditoria auditoria,
    IUnidadDeTrabajo unidadDeTrabajo,
    TimeProvider reloj)
{
    public async Task<ResultadoInicioSesion> EjecutarAsync(ComandoIniciarSesion comando, CancellationToken cancelacion)
    {
        var ahora = reloj.GetUtcNow();
        var usuario = await BuscarUsuarioAsync(comando.NombreUsuario, cancelacion);

        var bloqueado = usuario?.EstaBloqueado(ahora) ?? false;
        var verificacion = hasheador.Verificar(usuario?.HashContrasena, comando.Contrasena);
        var motivoRechazo = MotivoDeRechazo(usuario, bloqueado, verificacion);

        if (usuario is null || motivoRechazo is not null)
        {
            if (usuario is { Activo: true } && !bloqueado)
            {
                usuario.RegistrarIntentoFallido(ahora);
            }

            auditoria.Registrar(
                TipoEventoAuditoria.InicioSesionFallido,
                usuario?.Id,
                usuario?.NombreUsuario ?? comando.NombreUsuario,
                motivoRechazo,
                comando.DireccionIp);
            await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
            throw new ExcepcionCredencialesInvalidas();
        }

        if (verificacion == ResultadoVerificacionContrasena.CorrectaConHashObsoleto)
        {
            usuario.ActualizarHashContrasena(hasheador.Hashear(comando.Contrasena));
        }

        usuario.RegistrarAccesoExitoso(ahora);
        var sesion = Sesion.Iniciar(usuario.Id, ahora, emisorTokens.Vigencia);
        sesiones.Agregar(sesion);
        var token = emisorTokens.Emitir(sesion, usuario);

        auditoria.Registrar(TipoEventoAuditoria.InicioSesionExitoso, usuario.Id, usuario.NombreUsuario, null, comando.DireccionIp);
        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);

        return new ResultadoInicioSesion(
            token.Token,
            token.ExpiraEn,
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.DebeCambiarContrasena(ahora));
    }

    private async Task<Usuario?> BuscarUsuarioAsync(string nombreUsuario, CancellationToken cancelacion)
    {
        try
        {
            var normalizado = ReglasDeNombreUsuario.Normalizar(nombreUsuario);
            return await usuarios.ObtenerPorNombreUsuarioAsync(normalizado, cancelacion);
        }
        catch (ExcepcionDeValidacion)
        {
            return null;
        }
    }

    private static string? MotivoDeRechazo(Usuario? usuario, bool bloqueado, ResultadoVerificacionContrasena verificacion)
    {
        if (usuario is null)
        {
            return "Usuario inexistente.";
        }

        if (bloqueado)
        {
            return "Cuenta bloqueada temporalmente.";
        }

        if (!usuario.Activo)
        {
            return "Usuario desactivado.";
        }

        return verificacion == ResultadoVerificacionContrasena.Incorrecta ? "Contraseña incorrecta." : null;
    }
}
