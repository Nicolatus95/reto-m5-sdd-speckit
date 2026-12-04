using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Autenticacion;

public sealed record CambiarContrasenaComando(string? ContrasenaActual, string? ContrasenaNueva);

public class CambiarContrasena(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IUnidadDeTrabajo unidad,
    IHasheadorContrasena hasheador,
    PoliticaContrasena politicaContrasena,
    PoliticaBloqueo politicaBloqueo,
    PoliticaHistorialContrasena politicaHistorial,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    private const string MensajeActualIncorrecta = "La contraseña actual no es correcta.";
    private const string MensajeContrasenaReciente = "La contraseña nueva coincide con la actual o con una reciente; elija otra.";
    private const int LongitudMaximaContrasena = 256;

    public async Task<Resultado> EjecutarAsync(CambiarContrasenaComando comando, Actor actor, Guid sesionActualId)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(comando.ContrasenaActual) || comando.ContrasenaActual.Length > LongitudMaximaContrasena)
        {
            errores["contrasenaActual"] = ["La contraseña actual es obligatoria."];
        }

        if (string.IsNullOrEmpty(comando.ContrasenaNueva))
        {
            errores["contrasenaNueva"] = ["La contraseña nueva es obligatoria."];
        }

        if (errores.Count > 0)
        {
            return Resultado.Fallo(Error.Validacion(errores));
        }

        for (var intento = 1; ; intento++)
        {
            var ultimoIntento = intento == ReintentosPorConflicto.MaximoIntentos;
            var resultado = await IntentarAsync(comando, actor, sesionActualId, ultimoIntento);
            if (resultado.Error?.Tipo != TipoError.Conflicto || ultimoIntento)
            {
                return resultado;
            }

            unidad.DescartarCambios();
        }
    }

    private async Task<Resultado> IntentarAsync(
        CambiarContrasenaComando comando, Actor actor, Guid sesionActualId, bool ultimoIntento)
    {
        var usuario = await usuarios.ObtenerConHistorialContrasenasAsync(actor.UsuarioId);
        if (usuario is not { Activo: true })
        {
            return Resultado.Fallo(Error.NoAutenticado());
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (usuario.EstaBloqueado(ahora))
        {
            // Bloqueada: no se verifica nada y el resultado es el mismo que con una contraseña actual incorrecta.
            await registro.RegistrarAsync(
                usuario.Id, usuario.NombreUsuario, AccionSeguridad.CambioContrasena, ResultadoSeguridad.Rechazado, usuario.Id, "cuenta bloqueada");
            var rechazo = await unidad.GuardarCambiosAsync();
            return ResultadoDeActualIncorrecta(rechazo, ultimoIntento);
        }

        if (!hasheador.Verificar(usuario.HashContrasena, comando.ContrasenaActual!))
        {
            var bloqueado = usuario.RegistrarIntentoFallido(politicaBloqueo, ahora);
            await registro.RegistrarAsync(
                usuario.Id, usuario.NombreUsuario, AccionSeguridad.CambioContrasena, ResultadoSeguridad.Fallido, usuario.Id, "contraseña actual incorrecta");
            if (bloqueado)
            {
                await registro.RegistrarAsync(
                    usuario.Id,
                    usuario.NombreUsuario,
                    AccionSeguridad.Bloqueo,
                    ResultadoSeguridad.Rechazado,
                    usuario.Id,
                    $"bloqueo temporal hasta {usuario.BloqueadoHastaUtc:O}");
            }

            return ResultadoDeActualIncorrecta(await unidad.GuardarCambiosAsync(), ultimoIntento);
        }

        var problemas = politicaContrasena.Validar(comando.ContrasenaNueva!, usuario.NombreUsuario);
        if (problemas.Count > 0)
        {
            return Resultado.Fallo(Error.Validacion("contrasenaNueva", problemas.ToArray()));
        }

        var recientes = politicaHistorial.SeleccionarRecientes(usuario.HashContrasena, usuario.HistorialContrasenas);
        if (politicaHistorial.EsReutilizada(recientes, hash => hasheador.Verificar(hash, comando.ContrasenaNueva!)))
        {
            await registro.RegistrarAsync(
                usuario.Id, usuario.NombreUsuario, AccionSeguridad.CambioContrasena, ResultadoSeguridad.Rechazado, usuario.Id, "contraseña reciente");
            var guardadoRechazo = await unidad.GuardarCambiosAsync();
            return !guardadoRechazo.EsExitoso && !ultimoIntento
                ? guardadoRechazo
                : Resultado.Fallo(Error.Validacion("contrasenaNueva", MensajeContrasenaReciente));
        }

        usuario.EstablecerContrasena(hasheador.Hashear(comando.ContrasenaNueva!), exigirCambio: false, ahora, politicaHistorial);
        usuario.RegistrarInicioExitoso();
        await sesiones.CerrarTodasDeUsuarioAsync(usuario.Id, MotivoCierreSesion.ContrasenaCambiada, ahora, sesionActualId);
        await registro.RegistrarAsync(
            usuario.Id, usuario.NombreUsuario, AccionSeguridad.CambioContrasena, ResultadoSeguridad.Exitoso, usuario.Id);
        return await unidad.GuardarCambiosAsync();
    }

    private static Resultado ResultadoDeActualIncorrecta(Resultado guardado, bool ultimoIntento) =>
        !guardado.EsExitoso && !ultimoIntento
            ? guardado
            : Resultado.Fallo(Error.Validacion("contrasenaActual", MensajeActualIncorrecta));
}
