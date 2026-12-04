using System.Text.RegularExpressions;

namespace Api.Pruebas.Apoyo;

public sealed record OperacionContrato(string Ruta, string Metodo, string? OpcionMenu, bool SoloSesion);

/// <summary>Lector de texto mínimo del contrato OpenAPI (research.md R15), basado en la sangría de 2 espacios.</summary>
public static partial class LectorContrato
{
    private static readonly string[] Metodos = ["get", "post", "put", "patch", "delete"];

    public static string LocalizarArchivo()
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio is not null)
        {
            var candidato = Path.Combine(directorio.FullName, "specs", "001-modulo-seguridad", "contracts", "api-seguridad.openapi.yaml");
            if (File.Exists(candidato))
            {
                return candidato;
            }

            directorio = directorio.Parent;
        }

        throw new FileNotFoundException("No se encontró el contrato OpenAPI subiendo desde el directorio de las pruebas.");
    }

    public static IReadOnlyList<OperacionContrato> Leer() => Analizar(File.ReadAllLines(LocalizarArchivo()));

    public static IReadOnlyList<OperacionContrato> Analizar(IEnumerable<string> lineas)
    {
        var operaciones = new List<OperacionContrato>();
        var enPaths = false;
        string? ruta = null;
        string? metodo = null;
        string? opcion = null;
        var soloSesion = false;

        void Cerrar()
        {
            if (ruta is not null && metodo is not null)
            {
                operaciones.Add(new OperacionContrato(ruta, metodo.ToUpperInvariant(), opcion, soloSesion));
            }

            metodo = null;
            opcion = null;
            soloSesion = false;
        }

        foreach (var linea in lineas)
        {
            if (linea.StartsWith("paths:", StringComparison.Ordinal))
            {
                enPaths = true;
                continue;
            }

            if (enPaths && linea.Length > 0 && !char.IsWhiteSpace(linea[0]))
            {
                break;
            }

            if (!enPaths)
            {
                continue;
            }

            if (RutaRegex().Match(linea) is { Success: true } rutaMatch)
            {
                Cerrar();
                ruta = rutaMatch.Groups[1].Value;
            }
            else if (MetodoRegex().Match(linea) is { Success: true } metodoMatch
                     && Metodos.Contains(metodoMatch.Groups[1].Value))
            {
                Cerrar();
                metodo = metodoMatch.Groups[1].Value;
            }
            else if (OpcionRegex().Match(linea) is { Success: true } opcionMatch)
            {
                opcion = opcionMatch.Groups[1].Value.Trim();
            }
            else if (SoloSesionRegex().IsMatch(linea))
            {
                soloSesion = true;
            }
        }

        Cerrar();
        return operaciones;
    }

    [GeneratedRegex(@"^  (/\S*):\s*$")]
    private static partial Regex RutaRegex();

    [GeneratedRegex(@"^    (\w+):\s*$")]
    private static partial Regex MetodoRegex();

    [GeneratedRegex(@"^      x-opcion-menu:\s*(\S.*)$")]
    private static partial Regex OpcionRegex();

    [GeneratedRegex(@"^      x-solo-sesion:\s*true\s*$")]
    private static partial Regex SoloSesionRegex();
}
