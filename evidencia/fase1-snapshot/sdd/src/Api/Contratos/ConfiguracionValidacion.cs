using Aplicacion.Comun;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Api.Contratos;

public static class ConfiguracionValidacion
{
    private const string MensajeGenerico = "El valor no es válido.";
    private const string MensajeCuerpo = "El cuerpo de la solicitud es obligatorio y debe ser un JSON válido.";

    public static IServiceCollection AgregarRespuestaDeValidacion(this IServiceCollection servicios)
    {
        servicios.Configure<ApiBehaviorOptions>(o =>
            o.InvalidModelStateResponseFactory = contexto =>
                Error.Validacion(ConstruirErrores(contexto.ModelState)).ComoRespuesta());
        return servicios;
    }

    public static IReadOnlyDictionary<string, string[]> ConstruirErrores(ModelStateDictionary estado)
    {
        var errores = new Dictionary<string, string[]>();
        foreach (var (clave, entrada) in estado.Where(e => e.Value?.Errors.Count > 0))
        {
            var campo = NormalizarCampo(clave);
            var mensajes = entrada!.Errors
                .Select(e => ObtenerMensaje(campo, e))
                .Distinct()
                .ToArray();
            errores[campo] = errores.TryGetValue(campo, out var previos)
                ? previos.Concat(mensajes).Distinct().ToArray()
                : mensajes;
        }

        return errores;
    }

    private static string NormalizarCampo(string clave)
    {
        var limpia = clave.StartsWith("$.", StringComparison.Ordinal) ? clave[2..] : clave;
        if (limpia is "" or "$")
        {
            return "cuerpo";
        }

        var partes = limpia.Split('.').Select(p => p.Length == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]);
        return string.Join('.', partes);
    }

    private static string ObtenerMensaje(string campo, ModelError error)
    {
        if (campo == "cuerpo")
        {
            return MensajeCuerpo;
        }

        return error.Exception is not null
               || string.IsNullOrWhiteSpace(error.ErrorMessage)
               || EsMensajeInterno(error.ErrorMessage)
            ? MensajeGenerico
            : error.ErrorMessage;
    }

    private static bool EsMensajeInterno(string mensaje) =>
        mensaje.Contains("JSON", StringComparison.Ordinal)
        || mensaje.Contains("System.", StringComparison.Ordinal)
        || mensaje.Contains("LineNumber", StringComparison.Ordinal)
        || mensaje.Contains("Path:", StringComparison.Ordinal);
}
