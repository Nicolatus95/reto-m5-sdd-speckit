using Dominio.Constantes;
using Dominio.Entidades;

namespace Dominio.Reglas;

public static class ReglaAdministracion
{
    public static bool EsAdministrador(Usuario usuario)
    {
        if (!usuario.Activo)
        {
            return false;
        }

        var permisos = CalculoPermisos.Calcular(usuario.Roles);
        return permisos.Contains(OpcionesMenu.SeguridadUsuarios)
            && permisos.Contains(OpcionesMenu.SeguridadRoles);
    }

    public static int ContarAdministradoresActivos(IEnumerable<Usuario> usuarios) =>
        usuarios.Count(EsAdministrador);

    public static bool EsAutodesactivacion(Guid actorId, Guid objetivoId) => actorId == objetivoId;
}
