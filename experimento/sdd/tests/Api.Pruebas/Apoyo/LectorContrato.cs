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

    public static IReadOnlyList<string> LeerPropiedades(string esquema) =>
        LeerPropiedades(File.ReadAllLines(LocalizarArchivo()), esquema);

    public static IReadOnlyList<string> LeerPropiedades(IEnumerable<string> lineas, string esquema) =>
        BloqueDePropiedades(lineas, esquema)
            .Select(linea => PropiedadRegex().Match(linea))
            .Where(coincidencia => coincidencia.Success)
            .Select(coincidencia => coincidencia.Groups[1].Value)
            .ToList();

    public static IReadOnlyList<string> LeerValoresEnum(string esquema, string propiedad) =>
        LeerValoresEnum(File.ReadAllLines(LocalizarArchivo()), esquema, propiedad);

    public static IReadOnlyList<string> LeerValoresEnum(IEnumerable<string> lineas, string esquema, string propiedad)
    {
        var valores = new List<string>();
        var enPropiedad = false;
        var enEnum = false;
        foreach (var linea in BloqueDePropiedades(lineas, esquema))
        {
            if (PropiedadRegex().Match(linea) is { Success: true } coincidencia)
            {
                enPropiedad = coincidencia.Groups[1].Value == propiedad;
                enEnum = false;
            }
            else if (enPropiedad && EnumRegex().IsMatch(linea))
            {
                enEnum = true;
            }
            else if (enPropiedad && enEnum && ValorEnumRegex().Match(linea) is { Success: true } valor)
            {
                valores.Add(valor.Groups[1].Value);
            }
            else if (enEnum)
            {
                enEnum = false;
            }
        }

        return valores;
    }

    private static IEnumerable<string> BloqueDePropiedades(IEnumerable<string> lineas, string esquema)
    {
        var enEsquemas = false;
        var enEsquema = false;
        var enPropiedades = false;
        foreach (var linea in lineas)
        {
            if (linea.StartsWith("  schemas:", StringComparison.Ordinal))
            {
                enEsquemas = true;
            }
            else if (!enEsquemas)
            {
                continue;
            }
            else if (EsquemaRegex().Match(linea) is { Success: true } coincidencia)
            {
                enEsquema = coincidencia.Groups[1].Value == esquema;
                enPropiedades = false;
            }
            else if (enEsquema && PropiedadesRegex().IsMatch(linea))
            {
                enPropiedades = true;
            }
            else if (enEsquema && enPropiedades && SangriaDeLinea(linea) > 6)
            {
                yield return linea;
            }
            else if (enEsquema && linea.Trim().Length > 0)
            {
                enPropiedades = false;
            }
        }
    }

    private static int SangriaDeLinea(string linea) => linea.Length - linea.TrimStart().Length;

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

    [GeneratedRegex(@"^    (\w+):\s*$")]
    private static partial Regex EsquemaRegex();

    [GeneratedRegex(@"^      properties:\s*$")]
    private static partial Regex PropiedadesRegex();

    [GeneratedRegex(@"^        (\w+):")]
    private static partial Regex PropiedadRegex();

    [GeneratedRegex(@"^          enum:\s*$")]
    private static partial Regex EnumRegex();

    [GeneratedRegex(@"^            - (\S+)\s*$")]
    private static partial Regex ValorEnumRegex();
}
