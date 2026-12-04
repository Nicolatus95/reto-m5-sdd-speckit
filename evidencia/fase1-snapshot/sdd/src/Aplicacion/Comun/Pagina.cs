namespace Aplicacion.Comun;

public sealed record Pagina<T>(IReadOnlyList<T> Elementos, int NumeroPagina, int Tamano, int Total)
{
    public Pagina<TDestino> Convertir<TDestino>(Func<T, TDestino> conversion) =>
        new(Elementos.Select(conversion).ToList(), NumeroPagina, Tamano, Total);
}

public static class ParametrosPagina
{
    public const int TamanoPorDefecto = 20;
    public const int TamanoMaximo = 100;

    public static Error? Validar(int? pagina, int? tamano)
    {
        var errores = new Dictionary<string, string[]>();
        if (pagina is < 1)
        {
            errores["pagina"] = ["La página debe ser 1 o mayor."];
        }

        if (tamano is < 1 or > TamanoMaximo)
        {
            errores["tamano"] = [$"El tamaño debe estar entre 1 y {TamanoMaximo}."];
        }

        return errores.Count == 0 ? null : Error.Validacion(errores);
    }

    public static (int Pagina, int Tamano) Normalizar(int? pagina, int? tamano) =>
        (Math.Max(pagina ?? 1, 1), Math.Clamp(tamano ?? TamanoPorDefecto, 1, TamanoMaximo));
}
