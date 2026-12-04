using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Pruebas.Autenticacion;

public class CambiarContrasenaPruebas
{
    private const string Nueva = "Nuevo9!kQm2#Zp7";
    private const string Incorrecta = "contraseña-incorrecta-1";
    private readonly EscenarioPrueba _e = new();

    private CambiarContrasena Caso(PoliticaHistorialContrasena? historial = null) => new(
        _e.Usuarios, _e.Sesiones, _e.Unidad, _e.Hasheador, _e.PoliticaContrasena, _e.PoliticaBloqueo,
        historial ?? _e.PoliticaHistorialContrasena, _e.Registro, _e.Reloj);

    private static string Contrasena(int numero) => $"Nuevo{numero}9!kQm2#Zp7";

    /// <summary>Deja al usuario con la contraseña 5 y el historial 1 a 4 (la inicial 0 ya fue podada).</summary>
    private async Task<(Usuario Usuario, Sesion Sesion)> UsuarioConHistorialAsync()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        var actual = EscenarioPrueba.ContrasenaValida;
        for (var numero = 1; numero <= 5; numero++)
        {
            Assert.True((await Cambiar(usuario, sesion, actual, Contrasena(numero))).EsExitoso);
            actual = Contrasena(numero);
        }

        return (usuario, sesion);
    }

    private Task<Resultado> Cambiar(Usuario usuario, Sesion sesion, string? actual, string? nueva) =>
        Caso().EjecutarAsync(
            new CambiarContrasenaComando(actual, nueva), new Actor(usuario.Id, usuario.NombreUsuario), sesion.Id);

    [Fact]
    public async Task Un_cambio_correcto_actualiza_el_hash_anula_el_cambio_pendiente_y_registra_el_evento()
    {
        var usuario = _e.CrearUsuario("carlos", debeCambiarContrasena: true);
        var (sesion, _) = _e.AbrirSesion(usuario);

        var resultado = await Cambiar(usuario, sesion, EscenarioPrueba.ContrasenaValida, Nueva);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(_e.Hasheador.Hashear(Nueva), usuario.HashContrasena);
        Assert.False(usuario.DebeCambiarContrasena);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.CambioContrasena, evento.Accion);
        Assert.Equal(ResultadoSeguridad.Exitoso, evento.Resultado);
        Assert.DoesNotContain(Nueva, evento.Detalle ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_cambio_correcto_actualiza_la_fecha_mueve_la_anterior_al_historial_y_poda()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        var contrasenaActual = EscenarioPrueba.ContrasenaValida;
        var inicial = usuario.HashContrasena;

        for (var cambio = 1; cambio <= 6; cambio++)
        {
            _e.Reloj.Advance(TimeSpan.FromDays(1));
            var nueva = $"Nuevo{cambio}9!kQm2#Zp7";
            Assert.True((await Cambiar(usuario, sesion, contrasenaActual, nueva)).EsExitoso);
            contrasenaActual = nueva;
        }

        Assert.Equal(_e.Ahora, usuario.ContrasenaCambiadaUtc);
        Assert.Equal(4, usuario.HistorialContrasenas.Count);
        Assert.DoesNotContain(inicial, usuario.HistorialContrasenas.Select(h => h.HashContrasena));
        Assert.Contains(_e.Hasheador.Hashear("Nuevo59!kQm2#Zp7"), usuario.HistorialContrasenas.Select(h => h.HashContrasena));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(4)]
    [InlineData(3)]
    [InlineData(2)]
    [InlineData(1)]
    public async Task Rechaza_la_actual_y_cada_una_de_las_anteriores_recientes(int reutilizada)
    {
        var (usuario, sesion) = await UsuarioConHistorialAsync();
        var hashAntes = usuario.HashContrasena;

        var resultado = await Cambiar(usuario, sesion, Contrasena(5), Contrasena(reutilizada));

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("contrasenaNueva"));
        Assert.False(resultado.Error.Detalles.ContainsKey("contrasenaActual"));
        Assert.Equal(hashAntes, usuario.HashContrasena);
    }

    [Fact]
    public async Task Acepta_una_contrasena_que_ya_salio_del_conjunto_reciente()
    {
        var (usuario, sesion) = await UsuarioConHistorialAsync();

        var resultado = await Cambiar(usuario, sesion, Contrasena(5), EscenarioPrueba.ContrasenaValida);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(_e.Hasheador.Hashear(EscenarioPrueba.ContrasenaValida), usuario.HashContrasena);
    }

    [Fact]
    public async Task El_rechazo_por_reutilizacion_no_cuenta_como_intento_fallido_ni_bloquea_y_guarda_el_evento()
    {
        var (usuario, sesion) = await UsuarioConHistorialAsync();
        var eventosAntes = _e.Almacen.Eventos.Count;

        for (var i = 0; i < 7; i++)
        {
            await Cambiar(usuario, sesion, Contrasena(5), Contrasena(3));
        }

        Assert.Equal(0, usuario.IntentosFallidos);
        Assert.False(usuario.EstaBloqueado(_e.Ahora));
        var nuevos = _e.Almacen.Eventos.Skip(eventosAntes).ToList();
        Assert.Equal(7, nuevos.Count);
        Assert.All(nuevos, evento =>
        {
            Assert.Equal(AccionSeguridad.CambioContrasena, evento.Accion);
            Assert.Equal(ResultadoSeguridad.Rechazado, evento.Resultado);
            Assert.Equal("contraseña reciente", evento.Detalle);
        });
    }

    [Fact]
    public async Task Con_la_actual_incorrecta_y_una_nueva_reciente_solo_informa_de_la_actual_y_cuenta_como_fallo()
    {
        var (usuario, sesion) = await UsuarioConHistorialAsync();

        var resultado = await Cambiar(usuario, sesion, Incorrecta, Contrasena(3));

        Assert.Equal(["contrasenaActual"], resultado.Error!.Detalles!.Keys);
        Assert.Equal(1, usuario.IntentosFallidos);
    }

    [Fact]
    public async Task Con_cantidad_uno_solo_se_rechaza_la_actual()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        var caso = Caso(new PoliticaHistorialContrasena(1));
        var actor = new Actor(usuario.Id, usuario.NombreUsuario);
        await caso.EjecutarAsync(new CambiarContrasenaComando(EscenarioPrueba.ContrasenaValida, Contrasena(1)), actor, sesion.Id);

        var igualALaActual = await caso.EjecutarAsync(new CambiarContrasenaComando(Contrasena(1), Contrasena(1)), actor, sesion.Id);
        var anterior = await caso.EjecutarAsync(
            new CambiarContrasenaComando(Contrasena(1), EscenarioPrueba.ContrasenaValida), actor, sesion.Id);

        Assert.Equal(TipoError.Validacion, igualALaActual.Error!.Tipo);
        Assert.True(anterior.EsExitoso);
        Assert.Empty(usuario.HistorialContrasenas);
    }

    [Fact]
    public async Task Una_actual_incorrecta_no_modifica_la_contrasena_y_cuenta_como_fallo()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        var hashAntes = usuario.HashContrasena;

        var resultado = await Cambiar(usuario, sesion, Incorrecta, Nueva);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("contrasenaActual"));
        Assert.Equal(hashAntes, usuario.HashContrasena);
        Assert.Equal(1, usuario.IntentosFallidos);
        Assert.Equal(ResultadoSeguridad.Fallido, Assert.Single(_e.Almacen.Eventos).Resultado);
    }

    [Fact]
    public async Task El_quinto_fallo_bloquea_la_cuenta_y_registra_el_bloqueo_sin_cerrar_sesiones()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);

        for (var i = 0; i < 5; i++)
        {
            await Cambiar(usuario, sesion, Incorrecta, Nueva);
        }

        Assert.True(usuario.EstaBloqueado(_e.Ahora));
        Assert.Single(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);
        Assert.Null(sesion.CerradaUtc);
    }

    [Fact]
    public async Task Con_la_cuenta_bloqueada_se_rechaza_sin_verificar_y_con_el_mismo_resultado()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        var incorrecta = await Cambiar(usuario, sesion, Incorrecta, Nueva);
        for (var i = 0; i < 4; i++)
        {
            await Cambiar(usuario, sesion, Incorrecta, Nueva);
        }

        var verificacionesAntes = _e.Hasheador.Verificaciones;
        var conCorrecta = await Cambiar(usuario, sesion, EscenarioPrueba.ContrasenaValida, Nueva);

        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(incorrecta.Error),
            System.Text.Json.JsonSerializer.Serialize(conCorrecta.Error));
        Assert.Equal(verificacionesAntes, _e.Hasheador.Verificaciones);
        Assert.Equal(_e.Hasheador.Hashear(EscenarioPrueba.ContrasenaValida), usuario.HashContrasena);
        Assert.Equal(5, usuario.IntentosFallidos);
    }

    [Fact]
    public async Task El_exito_reinicia_el_contador_de_fallos()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        await Cambiar(usuario, sesion, Incorrecta, Nueva);
        await Cambiar(usuario, sesion, Incorrecta, Nueva);

        await Cambiar(usuario, sesion, EscenarioPrueba.ContrasenaValida, Nueva);

        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Theory]
    [InlineData("corta1!A")]
    [InlineData("todaenminusculas1!")]
    [InlineData("carlos-A1!xyzqw")]
    public async Task Rechaza_una_nueva_que_incumple_la_politica_sin_contar_como_fallo(string nueva)
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);

        var resultado = await Cambiar(usuario, sesion, EscenarioPrueba.ContrasenaValida, nueva);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("contrasenaNueva"));
        Assert.Equal(0, usuario.IntentosFallidos);
        Assert.Equal(_e.Hasheador.Hashear(EscenarioPrueba.ContrasenaValida), usuario.HashContrasena);
    }

    [Fact]
    public async Task Rechaza_una_nueva_igual_a_la_actual()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);

        var resultado = await Cambiar(usuario, sesion, EscenarioPrueba.ContrasenaValida, EscenarioPrueba.ContrasenaValida);

        Assert.Contains("actual o con una reciente", resultado.Error!.Detalles!["contrasenaNueva"][0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("x", null)]
    [InlineData("", "")]
    public async Task Rechaza_datos_vacios_con_validacion_por_campo(string? actual, string? nueva)
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);

        var resultado = await Cambiar(usuario, sesion, actual, nueva);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal(0, _e.Hasheador.Verificaciones);
    }

    [Fact]
    public async Task Cierra_las_demas_sesiones_sin_cerrar_la_actual()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (actual, _) = _e.AbrirSesion(usuario);
        var (otra, _) = _e.AbrirSesion(usuario);
        var (deOtroUsuario, _) = _e.AbrirSesion(_e.CrearUsuario("maria"));

        await Cambiar(usuario, actual, EscenarioPrueba.ContrasenaValida, Nueva);

        Assert.Null(actual.CerradaUtc);
        Assert.Equal(MotivoCierreSesion.ContrasenaCambiada, otra.MotivoCierre);
        Assert.Null(deOtroUsuario.CerradaUtc);
    }

    [Fact]
    public async Task Un_usuario_desactivado_o_inexistente_no_puede_cambiar_la_contrasena()
    {
        var baja = _e.CrearUsuario("baja", activo: false);
        var (sesion, _) = _e.AbrirSesion(baja);

        Assert.Equal(TipoError.NoAutenticado, (await Cambiar(baja, sesion, EscenarioPrueba.ContrasenaValida, Nueva)).Error!.Tipo);
        var fantasma = await Caso().EjecutarAsync(
            new CambiarContrasenaComando(EscenarioPrueba.ContrasenaValida, Nueva), new Actor(Guid.NewGuid(), "x"), sesion.Id);
        Assert.Equal(TipoError.NoAutenticado, fantasma.Error!.Tipo);
    }

    [Fact]
    public async Task Un_conflicto_de_version_se_reintenta_sin_duplicar_el_efecto()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Cambiar(usuario, sesion, Incorrecta, Nueva);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal(1, usuario.IntentosFallidos);
    }
}
