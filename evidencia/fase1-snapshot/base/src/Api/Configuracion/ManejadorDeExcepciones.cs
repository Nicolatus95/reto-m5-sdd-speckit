using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Api.Configuracion;

public sealed class ManejadorDeExcepciones(ILogger<ManejadorDeExcepciones> bitacora) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken cancelacion)
    {
        var problema = excepcion switch
        {
            ExcepcionDeValidacion validacion => Crear(StatusCodes.Status400BadRequest, "Solicitud inválida.", validacion.Message, validacion.Detalles),
            ExcepcionCredencialesInvalidas credenciales => Crear(StatusCodes.Status401Unauthorized, "No autenticado.", credenciales.Message),
            ExcepcionOperacionNoPermitida noPermitida => Crear(StatusCodes.Status403Forbidden, "Operación no permitida.", noPermitida.Message),
            ExcepcionNoEncontrado noEncontrado => Crear(StatusCodes.Status404NotFound, "No encontrado.", noEncontrado.Message),
            ExcepcionDeConflicto conflicto => Crear(StatusCodes.Status409Conflict, "Conflicto.", conflicto.Message),
            _ => null
        };

        if (problema is null)
        {
            bitacora.LogError(excepcion, "Error no controlado en {Metodo} {Ruta}.", contexto.Request.Method, contexto.Request.Path);
            problema = Crear(StatusCodes.Status500InternalServerError, "Error interno.", "Ocurrió un error inesperado.");
        }

        contexto.Response.StatusCode = problema.Status!.Value;
        await contexto.Response.WriteAsJsonAsync(problema, cancelacion);
        return true;
    }

    private static ProblemDetails Crear(int estado, string titulo, string detalle, IReadOnlyCollection<string>? errores = null)
    {
        var problema = new ProblemDetails { Status = estado, Title = titulo, Detail = detalle };
        if (errores is { Count: > 0 })
        {
            problema.Extensions["errores"] = errores;
        }

        return problema;
    }
}
