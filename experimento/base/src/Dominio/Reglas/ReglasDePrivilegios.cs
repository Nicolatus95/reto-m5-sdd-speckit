using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Dominio.Reglas;

public static class ReglasDePrivilegios
{
    public static void ValidarOtorgamiento(IReadOnlySet<OpcionMenu> opcionesDelActor, IEnumerable<OpcionMenu> opcionesAOtorgar)
    {
        if (!opcionesAOtorgar.All(opcionesDelActor.Contains))
        {
            throw new ExcepcionOperacionNoPermitida("No se pueden otorgar opciones de menú que el usuario en sesión no posee.");
        }
    }

    public static void ValidarGestion(IReadOnlySet<OpcionMenu> opcionesDelActor, IReadOnlySet<OpcionMenu> opcionesDelObjetivo)
    {
        if (!opcionesDelObjetivo.IsSubsetOf(opcionesDelActor))
        {
            throw new ExcepcionOperacionNoPermitida("No se puede gestionar a un usuario con más permisos que el usuario en sesión.");
        }
    }
}
