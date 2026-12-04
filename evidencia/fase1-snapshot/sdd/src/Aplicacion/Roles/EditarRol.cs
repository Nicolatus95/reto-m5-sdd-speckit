using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Roles;

public class EditarRol(
    IRepositorioRoles roles,
    IUnidadDeTrabajo unidad,
    ProtectorAdministracion protector,
    RegistrarEventoSeguridad registro) : ICasoDeUso
{
    public async Task<Resultado<RolDto>> EjecutarAsync(Guid id, SolicitudRolComando comando, Actor actor)
    {
        var errores = ValidadorRol.Validar(comando);
        if (errores.Count > 0)
        {
            return Resultado.Fallo<RolDto>(Error.Validacion(errores));
        }

        // La solicitud no lleva versión: el token de concurrencia de Rol.Version lo comprueba la base de datos al guardar.
        return await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var rol = await roles.ObtenerPorIdAsync(id);
            if (rol is null)
            {
                return Resultado.Fallo<RolDto>(Error.NoEncontrado("El rol no existe."));
            }

            var nombre = comando.Nombre!.Trim();
            if (await roles.ExistePorNombreNormalizadoAsync(Rol.NormalizarNombre(nombre), id))
            {
                return Resultado.Fallo<RolDto>(Error.Conflicto("Ya existe un rol con ese nombre."));
            }

            rol.Editar(nombre, comando.Opciones!);

            var proteccion = await protector.VerificarTrasCambioAsync();
            if (!proteccion.EsExitoso)
            {
                return Resultado.Fallo<RolDto>(proteccion.Error!);
            }

            await registro.RegistrarAsync(
                actor.UsuarioId, actor.NombreUsuario, AccionSeguridad.EdicionRol, ResultadoSeguridad.Exitoso, rol.Id, $"rol '{rol.Nombre}'");
            var guardado = await unidad.GuardarCambiosAsync();
            return guardado.EsExitoso ? Resultado.Exito(RolDto.Desde(rol)) : Resultado.Fallo<RolDto>(guardado.Error!);
        });
    }
}
