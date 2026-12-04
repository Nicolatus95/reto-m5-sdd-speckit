using Aplicacion.Comun;
using Microsoft.AspNetCore.Mvc;

namespace Api.Contratos;

public static class RespuestasProblema
{
    public const string TipoContenido = "application/problem+json";

    public static ProblemDetails Crear(Error error)
    {
        var estado = ObtenerEstado(error.Tipo);
        var problema = CrearBase(estado, error.Codigo, error.Mensaje);
        if (error.Detalles is { Count: > 0 })
        {
            problema.Extensions["errores"] = error.Detalles;
        }

        return problema;
    }

    public static ProblemDetails Crear(int estado, string codigo, string detalle) =>
        CrearBase(estado, codigo, detalle);

    public static IActionResult ComoRespuesta(this Error error) => Envolver(Crear(error));

    public static IActionResult ComoRespuesta(this Resultado resultado) =>
        resultado.Error is null
            ? throw new InvalidOperationException("Un resultado exitoso no es un error.")
            : resultado.Error.ComoRespuesta();

    public static IActionResult Envolver(ProblemDetails problema) =>
        new ObjectResult(problema)
        {
            StatusCode = problema.Status,
            ContentTypes = { TipoContenido },
        };

    public static Task EscribirAsync(HttpContext contexto, Error error) =>
        EscribirAsync(contexto, Crear(error));

    public static Task EscribirAsync(HttpContext contexto, ProblemDetails problema)
    {
        contexto.Response.StatusCode = problema.Status ?? StatusCodes.Status500InternalServerError;
        return contexto.Response.WriteAsJsonAsync(problema, options: null, contentType: TipoContenido);
    }

    public static int ObtenerEstado(TipoError tipo) => tipo switch
    {
        TipoError.Validacion => StatusCodes.Status400BadRequest,
        TipoError.NoAutenticado => StatusCodes.Status401Unauthorized,
        TipoError.Prohibido => StatusCodes.Status403Forbidden,
        TipoError.NoEncontrado => StatusCodes.Status404NotFound,
        TipoError.Conflicto => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static ProblemDetails CrearBase(int estado, string codigo, string detalle)
    {
        var problema = new ProblemDetails
        {
            Status = estado,
            Title = ObtenerTitulo(estado),
            Detail = detalle,
            Type = ObtenerTipo(estado),
        };
        problema.Extensions["codigo"] = codigo;
        return problema;
    }

    private static string ObtenerTitulo(int estado) => estado switch
    {
        StatusCodes.Status400BadRequest => "Solicitud no válida",
        StatusCodes.Status401Unauthorized => "No autenticado",
        StatusCodes.Status403Forbidden => "Acceso denegado",
        StatusCodes.Status404NotFound => "No encontrado",
        StatusCodes.Status409Conflict => "Conflicto",
        _ => "Error interno",
    };

    private static string ObtenerTipo(int estado) => estado switch
    {
        StatusCodes.Status400BadRequest => "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.1",
        StatusCodes.Status401Unauthorized => "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2",
        StatusCodes.Status403Forbidden => "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.4",
        StatusCodes.Status404NotFound => "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.5",
        StatusCodes.Status409Conflict => "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.10",
        _ => "https://www.rfc-editor.org/rfc/rfc9110#section-15.6.1",
    };
}
