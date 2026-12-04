using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Usuarios;

public sealed record EditarUsuarioComando(string? NombreCompleto, bool? Activo);

public class EditarUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IUnidadDeTrabajo unidad,
    ProtectorAdministracion protector,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<UsuarioDto>> EjecutarAsync(Guid id, EditarUsuarioComando comando, Actor actor)
    {
        var nombreCompleto = comando.NombreCompleto?.Trim();
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(nombreCompleto) || nombreCompleto.Length > Usuario.LongitudMaximaNombreCompleto)
        {
            errores["nombreCompleto"] = [$"El nombre completo es obligatorio y no puede superar {Usuario.LongitudMaximaNombreCompleto} caracteres."];
        }

        if (comando.Activo is null)
        {
            errores["activo"] = ["Debe indicar si el usuario está activo."];
        }

        if (errores.Count > 0)
        {
            return Resultado.Fallo<UsuarioDto>(Error.Validacion(errores));
        }

        return await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var usuario = await usuarios.ObtenerConRolesAsync(id);
            if (usuario is null)
            {
                return Resultado.Fallo<UsuarioDto>(Error.NoEncontrado("El usuario no existe."));
            }

            if (comando.Activo == false)
            {
                var autodesactivacion = protector.VerificarAutodesactivacion(actor.UsuarioId, id);
                if (!autodesactivacion.EsExitoso)
                {
                    return Resultado.Fallo<UsuarioDto>(autodesactivacion.Error!);
                }
            }

            var ahora = reloj.GetUtcNow().UtcDateTime;
            var cambioNombre = !string.Equals(usuario.NombreCompleto, nombreCompleto, StringComparison.Ordinal);
            var desactivando = comando.Activo == false && usuario.Activo;
            var reactivando = comando.Activo == true && !usuario.Activo;

            usuario.EditarNombreCompleto(nombreCompleto!);
            if (desactivando)
            {
                usuario.Desactivar();
                await sesiones.CerrarTodasDeUsuarioAsync(usuario.Id, MotivoCierreSesion.UsuarioDesactivado, ahora);
                var proteccion = await protector.VerificarTrasCambioAsync();
                if (!proteccion.EsExitoso)
                {
                    return Resultado.Fallo<UsuarioDto>(proteccion.Error!);
                }
            }
            else if (reactivando)
            {
                usuario.Reactivar();
            }

            if (cambioNombre)
            {
                await RegistrarAsync(actor, AccionSeguridad.EdicionUsuario, usuario);
            }

            if (desactivando)
            {
                await RegistrarAsync(actor, AccionSeguridad.DesactivacionUsuario, usuario);
            }

            if (reactivando)
            {
                await RegistrarAsync(actor, AccionSeguridad.ReactivacionUsuario, usuario);
            }

            var guardado = await unidad.GuardarCambiosAsync();
            return guardado.EsExitoso
                ? Resultado.Exito(UsuarioDto.Desde(usuario, ahora))
                : Resultado.Fallo<UsuarioDto>(guardado.Error!);
        });
    }

    private Task RegistrarAsync(Actor actor, AccionSeguridad accion, Usuario usuario) =>
        registro.RegistrarAsync(
            actor.UsuarioId, actor.NombreUsuario, accion, ResultadoSeguridad.Exitoso, usuario.Id, $"usuario '{usuario.NombreUsuario}'");
}
