using Dominio.Constantes;
using Dominio.Entidades;

namespace Dominio.Pruebas.Entidades;

public class RolPruebas
{
    [Fact]
    public void Se_crea_con_nombre_normalizado_y_opciones_sin_repeticion()
    {
        var rol = Rol.Crear("Consulta", [OpcionesMenu.Reportes, OpcionesMenu.Reportes]);

        Assert.Equal("CONSULTA", rol.NombreNormalizado);
        Assert.Equal([OpcionesMenu.Reportes], rol.Opciones);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rechaza_un_nombre_vacio(string nombre) =>
        Assert.Throws<ArgumentException>(() => Rol.Crear(nombre, [OpcionesMenu.Reportes]));

    [Fact]
    public void Rechaza_un_nombre_demasiado_largo() =>
        Assert.Throws<ArgumentException>(() => Rol.Crear(new string('a', 101), [OpcionesMenu.Reportes]));

    [Fact]
    public void Rechaza_opciones_vacias_o_fuera_del_catalogo()
    {
        Assert.Throws<ArgumentException>(() => Rol.Crear("A", []));
        Assert.Throws<ArgumentException>(() => Rol.Crear("A", ["Inexistente"]));
    }

    [Fact]
    public void Editar_reemplaza_las_opciones()
    {
        var rol = Rol.Crear("A", [OpcionesMenu.Reportes, OpcionesMenu.Catalogos]);

        rol.Editar("B", [OpcionesMenu.Catalogos, OpcionesMenu.Operaciones]);

        Assert.Equal("B", rol.Nombre);
        Assert.Equivalent(new[] { OpcionesMenu.Catalogos, OpcionesMenu.Operaciones }, rol.Opciones);
    }
}
