using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Usuarios;

public class AsignarRolesAUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    IUnidadDeTrabajo unidad,
    ProtectorAdministracion protector,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<UsuarioDto>> EjecutarAsync(Guid usuarioId, IReadOnlyList<Guid>? rolesIds, Actor actor)
    {
        if (rolesIds is null)
        {
            return Resultado.Fallo<UsuarioDto>(Error.Validacion("rolesIds", "Debe indicar la lista de roles (puede ser vacía)."));
        }

        var solicitados = rolesIds.Distinct().ToList();
        var encontrados = solicitados.Count == 0 ? [] : await roles.ObtenerPorIdsAsync(solicitados);
        if (encontrados.Count != solicitados.Count)
        {
            var faltantes = solicitados.Except(encontrados.Select(r => r.Id));
            return Resultado.Fallo<UsuarioDto>(Error.Validacion("rolesIds", $"Roles inexistentes: {string.Join(", ", faltantes)}."));
        }

        return await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var usuario = await usuarios.ObtenerConRolesAsync(usuarioId);
            if (usuario is null)
            {
                return Resultado.Fallo<UsuarioDto>(Error.NoEncontrado("El usuario no existe."));
            }

            usuario.AsignarRoles(encontrados);
            var proteccion = await protector.VerificarTrasCambioAsync();
            if (!proteccion.EsExitoso)
            {
                return Resultado.Fallo<UsuarioDto>(proteccion.Error!);
            }

            await registro.RegistrarAsync(
                actor.UsuarioId,
                actor.NombreUsuario,
                AccionSeguridad.AsignacionRoles,
                ResultadoSeguridad.Exitoso,
                usuario.Id,
                $"usuario '{usuario.NombreUsuario}': {encontrados.Count} rol(es)");
            var guardado = await unidad.GuardarCambiosAsync();
            return guardado.EsExitoso
                ? Resultado.Exito(UsuarioDto.Desde(usuario, reloj.GetUtcNow().UtcDateTime))
                : Resultado.Fallo<UsuarioDto>(guardado.Error!);
        });
    }
}
