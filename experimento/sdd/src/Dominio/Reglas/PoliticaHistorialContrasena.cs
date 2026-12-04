using Dominio.Entidades;

namespace Dominio.Reglas;

public class PoliticaHistorialContrasena
{
    private readonly int _cantidad;

    public PoliticaHistorialContrasena(int cantidad)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cantidad, 1);
        _cantidad = cantidad;
    }

    public IReadOnlyList<string> SeleccionarRecientes(string hashActual, IEnumerable<ContrasenaHistorica> historial) =>
        [hashActual, .. MasNuevasPrimero(historial).Take(_cantidad - 1).Select(h => h.HashContrasena)];

    public IReadOnlyList<ContrasenaHistorica> SeleccionarSobrantes(IEnumerable<ContrasenaHistorica> historial) =>
        MasNuevasPrimero(historial).Skip(_cantidad - 1).ToList();

    public bool EsReutilizada(IEnumerable<string> hashesRecientes, Func<string, bool> coincide) =>
        hashesRecientes.Any(coincide);

    private static IEnumerable<ContrasenaHistorica> MasNuevasPrimero(IEnumerable<ContrasenaHistorica> historial) =>
        historial
            .Select((contrasena, posicion) => (contrasena, posicion))
            .OrderByDescending(x => x.contrasena.EstablecidaUtc)
            .ThenByDescending(x => x.posicion)
            .Select(x => x.contrasena);
}
