using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Dominio.Pruebas.Entidades;

public class UsuarioPruebas
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly PoliticaBloqueo _politica = new(5, TimeSpan.FromMinutes(15));
    private readonly PoliticaHistorialContrasena _historial = new(5);
    private readonly PoliticaVigenciaContrasena _vigencia = new(TimeSpan.FromDays(90));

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

        usuario.EstablecerContrasena("nuevo", exigir, Ahora.AddDays(1), _historial);

        Assert.Equal("nuevo", usuario.HashContrasena);
        Assert.Equal(exigir, usuario.DebeCambiarContrasena);
    }

    [Fact]
    public void Crear_fija_la_fecha_de_la_contrasena_con_la_hora_recibida() =>
        Assert.Equal(Ahora, NuevoUsuario().ContrasenaCambiadaUtc);

    [Fact]
    public void Establecer_contrasena_actualiza_la_fecha()
    {
        var usuario = NuevoUsuario();

        usuario.EstablecerContrasena("nuevo", false, Ahora.AddDays(10), _historial);

        Assert.Equal(Ahora.AddDays(10), usuario.ContrasenaCambiadaUtc);
    }

    [Fact]
    public void Establecer_contrasena_mueve_la_actual_al_historial()
    {
        var usuario = NuevoUsuario();

        usuario.EstablecerContrasena("segundo", false, Ahora.AddDays(1), _historial);

        var anterior = Assert.Single(usuario.HistorialContrasenas);
        Assert.Equal("hash", anterior.HashContrasena);
        Assert.Equal(usuario.Id, anterior.UsuarioId);
        Assert.Equal(Ahora, anterior.EstablecidaUtc);
    }

    [Fact]
    public void Establecer_contrasena_poda_las_mas_antiguas_y_deja_cantidad_menos_uno()
    {
        var usuario = NuevoUsuario();

        for (var cambio = 1; cambio <= 6; cambio++)
        {
            usuario.EstablecerContrasena($"hash{cambio}", false, Ahora.AddDays(cambio), _historial);
        }

        Assert.Equal(4, usuario.HistorialContrasenas.Count);
        Assert.Equal(["hash2", "hash3", "hash4", "hash5"], usuario.HistorialContrasenas.Select(h => h.HashContrasena).Order());
        Assert.Equal("hash6", usuario.HashContrasena);
    }

    [Fact]
    public void Con_cantidad_uno_no_se_guarda_historial()
    {
        var usuario = NuevoUsuario();

        usuario.EstablecerContrasena("segundo", false, Ahora.AddDays(1), new PoliticaHistorialContrasena(1));

        Assert.Empty(usuario.HistorialContrasenas);
    }

    [Fact]
    public void Renovar_hash_no_toca_fecha_ni_historial()
    {
        var usuario = NuevoUsuario();

        usuario.RenovarHash("rehash");

        Assert.Equal("rehash", usuario.HashContrasena);
        Assert.Equal(Ahora, usuario.ContrasenaCambiadaUtc);
        Assert.Empty(usuario.HistorialContrasenas);
    }

    [Fact]
    public void La_contrasena_caduca_solo_despues_de_la_vigencia()
    {
        var usuario = NuevoUsuario();

        Assert.False(usuario.ContrasenaCaducada(_vigencia, Ahora.AddDays(90)));
        Assert.True(usuario.ContrasenaCaducada(_vigencia, Ahora.AddDays(90).AddTicks(1)));
    }

    [Fact]
    public void El_cambio_pendiente_es_el_indicador_o_la_caducidad()
    {
        var sinIndicador = NuevoUsuario();
        var conIndicador = Usuario.Crear("marta", "Marta", "hash", true, Ahora);
        var despues = Ahora.AddDays(91);

        Assert.False(sinIndicador.TieneCambioPendiente(_vigencia, Ahora.AddDays(1)));
        Assert.True(conIndicador.TieneCambioPendiente(_vigencia, Ahora.AddDays(1)));
        Assert.True(sinIndicador.TieneCambioPendiente(_vigencia, despues));
        Assert.True(conIndicador.TieneCambioPendiente(_vigencia, despues));
        Assert.False(conIndicador.ContrasenaCaducada(_vigencia, Ahora.AddDays(1)));
    }

    [Fact]
    public void Un_unico_cambio_resuelve_el_indicador_y_la_caducidad()
    {
        var usuario = Usuario.Crear("marta", "Marta", "hash", true, Ahora);
        var despues = Ahora.AddDays(91);
        Assert.True(usuario.DebeCambiarContrasena);
        Assert.True(usuario.ContrasenaCaducada(_vigencia, despues));

        usuario.EstablecerContrasena("nueva", false, despues, _historial);

        Assert.False(usuario.DebeCambiarContrasena);
        Assert.False(usuario.ContrasenaCaducada(_vigencia, despues));
        Assert.False(usuario.TieneCambioPendiente(_vigencia, despues));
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
