namespace Aplicacion.Comun;

public enum TipoError
{
    Validacion,
    NoEncontrado,
    Conflicto,
    NoAutenticado,
    Prohibido,
}

public sealed record Error(
    TipoError Tipo,
    string Codigo,
    string Mensaje,
    IReadOnlyDictionary<string, string[]>? Detalles = null)
{
    public static Error Validacion(string campo, params string[] mensajes) =>
        new(
            TipoError.Validacion,
            "validacion",
            "Los datos enviados no son válidos.",
            new Dictionary<string, string[]> { [campo] = mensajes });

    public static Error Validacion(IReadOnlyDictionary<string, string[]> detalles) =>
        new(TipoError.Validacion, "validacion", "Los datos enviados no son válidos.", detalles);

    public static Error NoEncontrado(string mensaje) => new(TipoError.NoEncontrado, "no_encontrado", mensaje);

    public static Error Conflicto(string mensaje) => new(TipoError.Conflicto, "conflicto", mensaje);

    public static Error CredencialesInvalidas() =>
        new(TipoError.NoAutenticado, "credenciales_invalidas", "Credenciales inválidas.");

    public static Error NoAutenticado() => new(TipoError.NoAutenticado, "no_autenticado", "Sesión no válida.");

    public static Error Prohibido() => new(TipoError.Prohibido, "prohibido", "No tiene permiso para esta operación.");

    public static Error CambioContrasenaRequerido() =>
        new(TipoError.Prohibido, "cambio_contrasena_requerido", "Debe cambiar su contraseña antes de continuar.");

    public static Error ContrasenaCaducada() =>
        new(TipoError.Prohibido, "contrasena_caducada", "Su contraseña caducó; debe cambiarla antes de continuar.");
}
