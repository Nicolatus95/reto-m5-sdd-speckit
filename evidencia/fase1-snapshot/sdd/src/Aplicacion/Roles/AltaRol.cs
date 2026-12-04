using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;

namespace Aplicacion.Roles;

public class AltaRol(IRepositorioRoles roles, IUnidadDeTrabajo unidad, RegistrarEventoSeguridad registro) : ICasoDeUso
{
    public async Task<Resultado<RolDto>> EjecutarAsync(SolicitudRolComando comando, Actor actor)
    {
        var errores = ValidadorRol.Validar(comando);
        if (errores.Count > 0)
        {
            return Resultado.Fallo<RolDto>(Error.Validacion(errores));
        }

        var nombre = comando.Nombre!.Trim();
        if (await roles.ExistePorNombreNormalizadoAsync(Rol.NormalizarNombre(nombre), null))
        {
            return Resultado.Fallo<RolDto>(Error.Conflicto("Ya existe un rol con ese nombre."));
        }

        var rol = Rol.Crear(nombre, comando.Opciones!);
        await roles.AgregarAsync(rol);
        await registro.RegistrarAsync(
            actor.UsuarioId, actor.NombreUsuario, AccionSeguridad.AltaRol, ResultadoSeguridad.Exitoso, rol.Id, $"rol '{rol.Nombre}'");

        var guardado = await unidad.GuardarCambiosAsync();
        return guardado.EsExitoso ? Resultado.Exito(RolDto.Desde(rol)) : Resultado.Fallo<RolDto>(guardado.Error!);
    }
}
