using Api.Contratos;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Middleware;

public class ManejadorExcepciones(ILogger<ManejadorExcepciones> registro) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken cancelacion)
    {
        registro.LogError(excepcion, "Excepción no controlada en {Metodo} {Ruta}", contexto.Request.Method, contexto.Request.Path);
        var problema = RespuestasProblema.Crear(
            StatusCodes.Status500InternalServerError,
            "error_interno",
            "Ocurrió un error inesperado. Intente de nuevo más tarde.");
        await RespuestasProblema.EscribirAsync(contexto, problema);
        return true;
    }
}
