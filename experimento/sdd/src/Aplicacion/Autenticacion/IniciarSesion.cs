using Aplicacion.Abstracciones;
using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Autenticacion;

public sealed record IniciarSesionComando(string? NombreUsuario, string? Contrasena);

public sealed record SesionIniciada(
    string Token,
    DateTime ExpiraAbsolutaUtc,
    int InactividadMinutos,
    Guid UsuarioId,
    string NombreUsuario,
    string NombreCompleto,
    bool DebeCambiarContrasena,
    bool ContrasenaCaducada);

public class IniciarSesion(
    IRepositorioUsuarios usuarios,
    IRepositorioSesiones sesiones,
    IUnidadDeTrabajo unidad,
    IHasheadorContrasena hasheador,
    IGeneradorTokens tokens,
    RegistrarEventoSeguridad registro,
    PoliticaBloqueo politicaBloqueo,
    PoliticaSesion politicaSesion,
    PoliticaVigenciaContrasena politicaVigencia,
    TimeProvider reloj) : ICasoDeUso
{
    private const int LongitudMaximaContrasena = 256;

    public async Task<Resultado<SesionIniciada>> EjecutarAsync(IniciarSesionComando comando)
    {
        var errores = Validar(comando);
        if (errores.Count > 0)
        {
            return Resultado.Fallo<SesionIniciada>(Error.Validacion(errores));
        }

        for (var intento = 1; ; intento++)
        {
            var ultimoIntento = intento == ReintentosPorConflicto.MaximoIntentos;
            var resultado = await IntentarAsync(comando.NombreUsuario!.Trim(), comando.Contrasena!, ultimoIntento);
            if (resultado.Error?.Tipo != TipoError.Conflicto || ultimoIntento)
            {
                return resultado;
            }

            // Otra operación modificó al mismo usuario (por ejemplo, otro intento fallido): se relee y se repite.
            unidad.DescartarCambios();
        }
    }

    private static Dictionary<string, string[]> Validar(IniciarSesionComando comando)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(comando.NombreUsuario))
        {
            errores["nombreUsuario"] = ["El nombre de usuario es obligatorio."];
        }

        if (string.IsNullOrEmpty(comando.Contrasena))
        {
            errores["contrasena"] = ["La contraseña es obligatoria."];
        }
        else if (comando.Contrasena.Length > LongitudMaximaContrasena)
        {
            errores["contrasena"] = ["La contraseña es demasiado larga."];
        }

        return errores;
    }

    private static string? ObtenerMotivoDeRechazo(Usuario? usuario, DateTime ahora) => usuario switch
    {
        null => "usuario inexistente",
        { Activo: false } => "usuario desactivado",
        _ when usuario.EstaBloqueado(ahora) => "cuenta bloqueada",
        _ => null,
    };

    private async Task<Resultado<SesionIniciada>> IntentarAsync(string nombre, string contrasena, bool ultimoIntento)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var usuario = await usuarios.ObtenerPorNombreNormalizadoAsync(ReglaNombreUsuario.Normalizar(nombre));
        var motivo = ObtenerMotivoDeRechazo(usuario, ahora);

        // Siempre se verifica un hash, aunque no pueda haber éxito, para igualar los tiempos de respuesta (R4).
        var hashAVerificar = motivo is null ? usuario!.HashContrasena : hasheador.HashFicticio;
        var contrasenaCorrecta = hasheador.Verificar(hashAVerificar, contrasena);
        if (motivo is null && !contrasenaCorrecta)
        {
            motivo = "contraseña incorrecta";
        }

        if (motivo is null)
        {
            return await AbrirSesionAsync(usuario!, contrasena, ahora);
        }

        var guardado = await RegistrarFalloAsync(usuario, nombre, motivo, ahora);
        return !guardado.EsExitoso && !ultimoIntento
            ? Resultado.Fallo<SesionIniciada>(guardado.Error!)
            : Resultado.Fallo<SesionIniciada>(Error.CredencialesInvalidas());
    }

    private async Task<Resultado> RegistrarFalloAsync(Usuario? usuario, string nombrePresentado, string motivo, DateTime ahora)
    {
        var bloqueado = false;
        if (usuario is { Activo: true } && motivo == "contraseña incorrecta")
        {
            bloqueado = usuario.RegistrarIntentoFallido(politicaBloqueo, ahora);
        }

        await registro.RegistrarAsync(
            usuario?.Id, nombrePresentado, AccionSeguridad.InicioSesion, ResultadoSeguridad.Fallido, detalle: motivo);
        if (bloqueado)
        {
            await registro.RegistrarAsync(
                usuario!.Id,
                nombrePresentado,
                AccionSeguridad.Bloqueo,
                ResultadoSeguridad.Rechazado,
                usuario.Id,
                $"bloqueo temporal hasta {usuario.BloqueadoHastaUtc:O}");
        }

        return await unidad.GuardarCambiosAsync();
    }

    private async Task<Resultado<SesionIniciada>> AbrirSesionAsync(Usuario usuario, string contrasena, DateTime ahora)
    {
        usuario.RegistrarInicioExitoso();
        if (hasheador.NecesitaRehash(usuario.HashContrasena))
        {
            usuario.RenovarHash(hasheador.Hashear(contrasena));
        }

        var (token, hashToken) = tokens.Generar();
        var expira = politicaSesion.CalcularExpiracion(ahora);
        var sesion = Sesion.Abrir(usuario.Id, hashToken, ahora, expira);
        await sesiones.AgregarAsync(sesion);
        await registro.RegistrarAsync(
            usuario.Id, usuario.NombreUsuario, AccionSeguridad.InicioSesion, ResultadoSeguridad.Exitoso, sesion.Id);
        var caducada = usuario.ContrasenaCaducada(politicaVigencia, ahora);
        if (caducada)
        {
            await registro.RegistrarAsync(
                usuario.Id,
                usuario.NombreUsuario,
                AccionSeguridad.CaducidadContrasena,
                ResultadoSeguridad.Rechazado,
                sesion.Id,
                "sesión limitada: contraseña caducada");
        }

        var guardado = await unidad.GuardarCambiosAsync();
        if (!guardado.EsExitoso)
        {
            return Resultado.Fallo<SesionIniciada>(guardado.Error!);
        }

        return Resultado.Exito(new SesionIniciada(
            token,
            expira,
            (int)politicaSesion.Inactividad.TotalMinutes,
            usuario.Id,
            usuario.NombreUsuario,
            usuario.NombreCompleto,
            usuario.TieneCambioPendiente(politicaVigencia, ahora),
            caducada));
    }
}
