using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Pruebas;

public class UsuarioPruebas
{
    private static readonly DateTimeOffset Ahora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static Usuario NuevoUsuario(bool requiereCambio = false) =>
        Usuario.Crear("Maria", "Maria López", "hash", Ahora, requiereCambio);

    [Fact]
    public void Crear_normaliza_el_nombre_de_usuario_y_lo_deja_activo()
    {
        var usuario = NuevoUsuario();

        Assert.Equal("maria", usuario.NombreUsuario);
        Assert.True(usuario.Activo);
    }

    [Fact]
    public void Los_permisos_son_la_union_de_los_permisos_de_sus_roles()
    {
        var usuario = NuevoUsuario();
        usuario.AsignarRoles(
        [
            Rol.Crear("A", null, [OpcionMenu.Catalogos, OpcionMenu.Reportes]),
            Rol.Crear("B", null, [OpcionMenu.Reportes, OpcionMenu.Operaciones])
        ]);

        Assert.Equal(
            new HashSet<OpcionMenu> { OpcionMenu.Catalogos, OpcionMenu.Reportes, OpcionMenu.Operaciones },
            usuario.OpcionesPermitidas(Ahora));
    }

    [Fact]
    public void Sin_roles_no_tiene_permisos()
    {
        Assert.Empty(NuevoUsuario().OpcionesPermitidas(Ahora));
    }

    [Fact]
    public void Usuario_desactivado_no_tiene_permisos_efectivos_pero_conserva_los_asignados()
    {
        var usuario = NuevoUsuario();
        usuario.AsignarRoles([Rol.Crear("A", null, [OpcionMenu.Reportes])]);

        usuario.Desactivar();

        Assert.Empty(usuario.OpcionesPermitidas(Ahora));
        Assert.Single(usuario.OpcionesAsignadas());
    }

    [Fact]
    public void Usuario_que_debe_cambiar_contrasena_no_tiene_permisos_efectivos()
    {
        var usuario = NuevoUsuario(requiereCambio: true);
        usuario.AsignarRoles([Rol.Crear("A", null, [OpcionMenu.Reportes])]);

        Assert.Empty(usuario.OpcionesPermitidas(Ahora));

        usuario.CambiarContrasena("nuevo", Ahora);

        Assert.Single(usuario.OpcionesPermitidas(Ahora));
        Assert.False(usuario.RequiereCambioContrasena);
    }

    [Fact]
    public void Asignar_roles_reemplaza_los_anteriores_y_deduplica()
    {
        var usuario = NuevoUsuario();
        var rol = Rol.Crear("A", null, []);
        usuario.AsignarRoles([Rol.Crear("Viejo", null, [])]);

        usuario.AsignarRoles([rol, rol]);

        Assert.Single(usuario.Roles);
    }

    [Fact]
    public void Se_bloquea_tras_el_maximo_de_intentos_fallidos()
    {
        var usuario = NuevoUsuario();

        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos - 1; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora);
            Assert.False(usuario.EstaBloqueado(Ahora));
        }

        usuario.RegistrarIntentoFallido(Ahora);

        Assert.True(usuario.EstaBloqueado(Ahora));
        Assert.True(usuario.EstaBloqueado(Ahora + PoliticaDeBloqueo.Duracion - TimeSpan.FromSeconds(1)));
        Assert.False(usuario.EstaBloqueado(Ahora + PoliticaDeBloqueo.Duracion));
    }

    [Fact]
    public void Un_acceso_exitoso_reinicia_el_contador()
    {
        var usuario = NuevoUsuario();
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos - 1; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora);
        }

        usuario.RegistrarAccesoExitoso(Ahora);
        usuario.RegistrarIntentoFallido(Ahora);

        Assert.False(usuario.EstaBloqueado(Ahora));
        Assert.Equal(1, usuario.IntentosFallidos);
        Assert.Equal(Ahora, usuario.UltimoAcceso);
    }

    [Fact]
    public void Despues_de_expirar_el_bloqueo_el_contador_comienza_de_nuevo()
    {
        var usuario = NuevoUsuario();
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora);
        }

        var despues = Ahora + PoliticaDeBloqueo.Duracion + TimeSpan.FromSeconds(1);
        usuario.RegistrarIntentoFallido(despues);

        Assert.False(usuario.EstaBloqueado(despues));
        Assert.Equal(1, usuario.IntentosFallidos);
    }

    [Fact]
    public void Activar_levanta_el_bloqueo()
    {
        var usuario = NuevoUsuario();
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora);
        }

        usuario.Desactivar();
        usuario.Activar();

        Assert.True(usuario.Activo);
        Assert.False(usuario.EstaBloqueado(Ahora));
    }

    [Fact]
    public void Editar_nombre_completo_valida_el_valor()
    {
        var usuario = NuevoUsuario();

        Assert.Throws<ExcepcionDeValidacion>(() => usuario.EditarNombreCompleto(" "));
        usuario.EditarNombreCompleto(" Nuevo Nombre ");
        Assert.Equal("Nuevo Nombre", usuario.NombreCompleto);
    }
}
