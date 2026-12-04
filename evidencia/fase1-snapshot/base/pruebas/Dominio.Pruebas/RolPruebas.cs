using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Dominio.Pruebas;

public class RolPruebas
{
    [Fact]
    public void Crear_elimina_opciones_duplicadas_y_limpia_el_nombre()
    {
        var rol = Rol.Crear("  Analista ", "  ", [OpcionMenu.Reportes, OpcionMenu.Reportes]);

        Assert.Equal("Analista", rol.Nombre);
        Assert.Null(rol.Descripcion);
        Assert.Single(rol.Opciones);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_exige_nombre(string nombre)
    {
        Assert.Throws<ExcepcionDeValidacion>(() => Rol.Crear(nombre, null, []));
    }

    [Fact]
    public void Crear_rechaza_opciones_inexistentes()
    {
        Assert.Throws<ExcepcionDeValidacion>(() => Rol.Crear("Rol", null, [(OpcionMenu)999]));
    }

    [Fact]
    public void Editar_reemplaza_los_datos()
    {
        var rol = Rol.Crear("Rol", null, [OpcionMenu.Catalogos]);

        rol.Editar("Otro", "desc", [OpcionMenu.Operaciones]);

        Assert.Equal("Otro", rol.Nombre);
        Assert.Equal([OpcionMenu.Operaciones], rol.Opciones);
    }

    [Fact]
    public void El_rol_administrador_tiene_todas_las_opciones_y_no_se_edita()
    {
        var administrador = Rol.CrearAdministrador();

        Assert.Equal(OpcionMenuExtensiones.Todas.Count, administrador.Opciones.Count);
        Assert.Throws<ExcepcionOperacionNoPermitida>(() => administrador.Editar("X", null, []));
    }

    [Fact]
    public void Catalogo_de_opciones_usa_los_codigos_de_los_requisitos()
    {
        var codigos = OpcionMenuExtensiones.Todas.Select(o => o.Codigo()).Order().ToArray();

        Assert.Equal(["Catalogos", "Operaciones", "Reportes", "Seguridad.Roles", "Seguridad.Usuarios"], codigos);
        Assert.True(OpcionMenuExtensiones.TryParsearCodigo("Seguridad.Usuarios", out var opcion));
        Assert.Equal(OpcionMenu.SeguridadUsuarios, opcion);
        Assert.False(OpcionMenuExtensiones.TryParsearCodigo("seguridad.usuarios", out _));
    }
}
