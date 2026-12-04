using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Usuarios;

public sealed record AltaUsuarioComando(
    string? NombreUsuario,
    string? NombreCompleto,
    string? ContrasenaInicial,
    IReadOnlyList<Guid>? RolesIds);

public class AltaUsuario(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    IUnidadDeTrabajo unidad,
    IHasheadorContrasena hasheador,
    PoliticaContrasena politicaContrasena,
    RegistrarEventoSeguridad registro,
    TimeProvider reloj) : ICasoDeUso
{
    public async Task<Resultado<UsuarioDto>> EjecutarAsync(AltaUsuarioComando comando, Actor actor)
    {
        var nombreUsuario = comando.NombreUsuario?.Trim();
        var nombreCompleto = comando.NombreCompleto?.Trim();
        var errores = new Dictionary<string, string[]>();

        if (!ReglaNombreUsuario.EsValido(nombreUsuario))
        {
            errores["nombreUsuario"] = ["El nombre de usuario debe tener entre 3 y 50 caracteres: letras, dígitos, punto, guion y guion bajo."];
        }

        if (string.IsNullOrEmpty(nombreCompleto) || nombreCompleto.Length > Usuario.LongitudMaximaNombreCompleto)
        {
            errores["nombreCompleto"] = [$"El nombre completo es obligatorio y no puede superar {Usuario.LongitudMaximaNombreCompleto} caracteres."];
        }

        var problemasContrasena = politicaContrasena.Validar(comando.ContrasenaInicial ?? string.Empty, nombreUsuario ?? string.Empty);
        if (problemasContrasena.Count > 0)
        {
            errores["contrasenaInicial"] = problemasContrasena.ToArray();
        }

        var idsSolicitados = (comando.RolesIds ?? []).Distinct().ToList();
        var rolesEncontrados = idsSolicitados.Count == 0 ? [] : await roles.ObtenerPorIdsAsync(idsSolicitados);
        if (rolesEncontrados.Count != idsSolicitados.Count)
        {
            var faltantes = idsSolicitados.Except(rolesEncontrados.Select(r => r.Id));
            errores["rolesIds"] = [$"Roles inexistentes: {string.Join(", ", faltantes)}."];
        }

        if (errores.Count > 0)
        {
            return Resultado.Fallo<UsuarioDto>(Error.Validacion(errores));
        }

        if (await usuarios.ObtenerPorNombreNormalizadoAsync(ReglaNombreUsuario.Normalizar(nombreUsuario!)) is not null)
        {
            return Resultado.Fallo<UsuarioDto>(Error.Conflicto("Ya existe un usuario con ese nombre de usuario."));
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var usuario = Usuario.Crear(
            nombreUsuario!, nombreCompleto!, hasheador.Hashear(comando.ContrasenaInicial!), debeCambiarContrasena: false, ahora);
        usuario.AsignarRoles(rolesEncontrados);
        await usuarios.AgregarAsync(usuario);
        await registro.RegistrarAsync(
            actor.UsuarioId, actor.NombreUsuario, AccionSeguridad.AltaUsuario, ResultadoSeguridad.Exitoso, usuario.Id, $"usuario '{usuario.NombreUsuario}'");

        var guardado = await unidad.GuardarCambiosAsync();
        return guardado.EsExitoso ? Resultado.Exito(UsuarioDto.Desde(usuario, ahora)) : Resultado.Fallo<UsuarioDto>(guardado.Error!);
    }
}
