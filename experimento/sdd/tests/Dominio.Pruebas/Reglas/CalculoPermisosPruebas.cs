using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class CalculoPermisosPruebas
{
    [Fact]
    public void Es_la_union_de_las_opciones_de_varios_roles_sin_repeticiones()
    {
        var uno = Rol.Crear("Uno", [OpcionesMenu.Reportes, OpcionesMenu.Catalogos]);
        var dos = Rol.Crear("Dos", [OpcionesMenu.Catalogos, OpcionesMenu.Operaciones]);

        var permisos = CalculoPermisos.Calcular([uno, dos]);

        Assert.Equal(3, permisos.Count);
        Assert.Equivalent(new[] { OpcionesMenu.Reportes, OpcionesMenu.Catalogos, OpcionesMenu.Operaciones }, permisos);
    }

    [Fact]
    public void Un_usuario_sin_roles_no_tiene_permisos() =>
        Assert.Empty(CalculoPermisos.Calcular([]));

    [Fact]
    public void Un_solo_rol_devuelve_sus_opciones() =>
        Assert.Equivalent(
            new[] { OpcionesMenu.Reportes },
            CalculoPermisos.Calcular([Rol.Crear("Uno", [OpcionesMenu.Reportes])]));
}
