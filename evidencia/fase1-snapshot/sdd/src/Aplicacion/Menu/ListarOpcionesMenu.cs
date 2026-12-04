using Aplicacion.Comun;
using Dominio.Constantes;

namespace Aplicacion.Menu;

public class ListarOpcionesMenu : ICasoDeUso
{
    public IReadOnlyList<OpcionPermitida> Ejecutar() =>
        OpcionesMenu.Todas.Select(c => new OpcionPermitida(c, OpcionesMenu.Nombres[c])).ToList();
}
