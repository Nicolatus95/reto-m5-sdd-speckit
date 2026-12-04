namespace Seguridad.Api.Configuracion;

public static class EncabezadosDeSeguridad
{
    public static IApplicationBuilder UsarEncabezadosDeSeguridad(this IApplicationBuilder aplicacion) =>
        aplicacion.Use(async (contexto, siguiente) =>
        {
            contexto.Response.OnStarting(() =>
            {
                var encabezados = contexto.Response.Headers;
                encabezados["X-Content-Type-Options"] = "nosniff";
                encabezados["X-Frame-Options"] = "DENY";
                encabezados["Referrer-Policy"] = "no-referrer";
                encabezados["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
                encabezados["Cache-Control"] = "no-store";
                encabezados["Pragma"] = "no-cache";
                return Task.CompletedTask;
            });

            await siguiente();
        });
}
