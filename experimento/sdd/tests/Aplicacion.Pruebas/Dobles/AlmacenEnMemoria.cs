using Dominio.Entidades;

namespace Aplicacion.Pruebas.Dobles;

public class AlmacenEnMemoria
{
    public List<Usuario> Usuarios { get; } = [];

    public List<Rol> Roles { get; } = [];

    public List<Sesion> Sesiones { get; } = [];

    public List<EventoSeguridad> Eventos { get; } = [];

    public int Guardados { get; set; }

    public int ProteccionesDeAdministracion { get; set; }

    public int ConflictosPendientes { get; set; }

    /// <summary>Estado al empezar la unidad de trabajo actual (la primera lectura); se descarta al guardar.</summary>
    public InstantaneaAlmacen? Base { get; private set; }

    public void AsegurarBase() => Base ??= InstantaneaAlmacen.Tomar(this);

    public void ConfirmarBase() => Base = null;

    public void RevertirBase()
    {
        Base?.Restaurar();
        Base = null;
    }
}
