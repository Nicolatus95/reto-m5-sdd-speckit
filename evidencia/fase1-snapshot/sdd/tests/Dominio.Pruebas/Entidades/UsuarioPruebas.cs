using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Dominio.Pruebas.Entidades;

public class UsuarioPruebas
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly PoliticaBloqueo _politica = new(5, TimeSpan.FromMinutes(15));

    private static Usuario NuevoUsuario() => Usuario.Crear("carlos", "Carlos Pérez", "hash", false, Ahora);

    [Fact]
    public void Se_crea_activo_con_nombre_normalizado()
    {
        var usuario = NuevoUsuario();

        Assert.True(usuario.Activo);
        Assert.Equal("CARLOS", usuario.NombreUsuarioNormalizado);
        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("con espacio")]
    public void Rechaza_un_nombre_de_usuario_invalido(string nombre) =>
        Assert.Throws<ArgumentException>(() => Usuario.Crear(nombre, "Carlos", "hash", false, Ahora));

    [Fact]
    public void Rechaza_un_nombre_completo_fuera_de_rango()
    {
        Assert.Throws<ArgumentException>(() => Usuario.Crear("carlos", "  ", "hash", false, Ahora));
        Assert.Throws<ArgumentException>(() => Usuario.Crear("carlos", new string('a', 151), "hash", false, Ahora));
    }

    [Fact]
    public void Desactivar_y_reactivar_conservan_roles_y_hash()
    {
        var usuario = NuevoUsuario();
        usuario.AsignarRoles([Rol.Crear("Consulta", [OpcionesMenu.Reportes])]);

        usuario.Desactivar();
        Assert.False(usuario.Activo);
        usuario.Reactivar();

        Assert.True(usuario.Activo);
        Assert.Single(usuario.Roles);
        Assert.Equal("hash", usuario.HashContrasena);
    }

    [Fact]
    public void Bloquea_al_quinto_fallo_consecutivo()
    {
        var usuario = NuevoUsuario();

        for (var i = 0; i < 4; i++)
        {
            Assert.False(usuario.RegistrarIntentoFallido(_politica, Ahora));
        }

        Assert.True(usuario.RegistrarIntentoFallido(_politica, Ahora));
        Assert.True(usuario.EstaBloqueado(Ahora));
        Assert.Equal(Ahora.AddMinutes(15), usuario.BloqueadoHastaUtc);
    }

    [Fact]
    public void Los_intentos_durante_el_bloqueo_no_cuentan_ni_lo_extienden()
    {
        var usuario = NuevoUsuario();
        for (var i = 0; i < 5; i++)
        {
            usuario.RegistrarIntentoFallido(_politica, Ahora);
        }

        var fin = usuario.BloqueadoHastaUtc;
        usuario.RegistrarIntentoFallido(_politica, Ahora.AddMinutes(5));

        Assert.Equal(5, usuario.IntentosFallidos);
        Assert.Equal(fin, usuario.BloqueadoHastaUtc);
    }

    [Fact]
    public void Al_vencer_el_bloqueo_el_contador_reinicia()
    {
        var usuario = NuevoUsuario();
        for (var i = 0; i < 5; i++)
        {
            usuario.RegistrarIntentoFallido(_politica, Ahora);
        }

        var despues = Ahora.AddMinutes(16);
        Assert.False(usuario.EstaBloqueado(despues));
        usuario.RegistrarIntentoFallido(_politica, despues);

        Assert.Equal(1, usuario.IntentosFallidos);
        Assert.Null(usuario.BloqueadoHastaUtc);
    }

    [Fact]
    public void Un_inicio_exitoso_reinicia_el_contador()
    {
        var usuario = NuevoUsuario();
        usuario.RegistrarIntentoFallido(_politica, Ahora);
        usuario.RegistrarIntentoFallido(_politica, Ahora);

        usuario.RegistrarInicioExitoso();

        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Establecer_contrasena_aplica_el_cambio_obligatorio(bool exigir)
    {
        var usuario = NuevoUsuario();

        usuario.EstablecerContrasena("nuevo", exigir);

        Assert.Equal("nuevo", usuario.HashContrasena);
        Assert.Equal(exigir, usuario.DebeCambiarContrasena);
    }

    [Fact]
    public void Asignar_roles_reemplaza_el_conjunto()
    {
        var usuario = NuevoUsuario();
        var a = Rol.Crear("A", [OpcionesMenu.Reportes]);
        var b = Rol.Crear("B", [OpcionesMenu.Catalogos]);
        usuario.AsignarRoles([a, b]);

        usuario.AsignarRoles([b]);

        Assert.Equal([b.Id], usuario.Roles.Select(r => r.Id));
    }
}
