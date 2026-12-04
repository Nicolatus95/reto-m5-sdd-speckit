using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Dominio.Pruebas.Reglas;

public class ReglaAdministracionPruebas
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private static Usuario Usuario(string nombre, params Rol[] roles)
    {
        var usuario = Dominio.Entidades.Usuario.Crear(nombre, nombre, "hash", false, Ahora);
        usuario.AsignarRoles(roles);
        return usuario;
    }

    private static readonly Rol SoloUsuarios = Rol.Crear("U", [OpcionesMenu.SeguridadUsuarios]);
    private static readonly Rol SoloRoles = Rol.Crear("R", [OpcionesMenu.SeguridadRoles]);
    private static readonly Rol Ambos = Rol.Crear("A", [OpcionesMenu.SeguridadUsuarios, OpcionesMenu.SeguridadRoles]);

    [Fact]
    public void Es_administrador_por_la_union_de_dos_roles() =>
        Assert.True(ReglaAdministracion.EsAdministrador(Usuario("uno", SoloUsuarios, SoloRoles)));

    [Fact]
    public void Con_una_sola_opcion_de_seguridad_no_lo_es() =>
        Assert.False(ReglaAdministracion.EsAdministrador(Usuario("uno", SoloUsuarios)));

    [Fact]
    public void Un_usuario_desactivado_no_cuenta()
    {
        var usuario = Usuario("uno", Ambos);
        usuario.Desactivar();

        Assert.False(ReglaAdministracion.EsAdministrador(usuario));
    }

    [Fact]
    public void Cuenta_solo_los_administradores_activos()
    {
        var desactivado = Usuario("tres", Ambos);
        desactivado.Desactivar();
        var usuarios = new[] { Usuario("uno", Ambos), Usuario("dos", SoloUsuarios, SoloRoles), desactivado, Usuario("cuatro") };

        Assert.Equal(2, ReglaAdministracion.ContarAdministradoresActivos(usuarios));
    }

    [Fact]
    public void Detecta_la_autodesactivacion()
    {
        var id = Guid.NewGuid();

        Assert.True(ReglaAdministracion.EsAutodesactivacion(id, id));
        Assert.False(ReglaAdministracion.EsAutodesactivacion(id, Guid.NewGuid()));
    }
}
