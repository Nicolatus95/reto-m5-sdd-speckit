using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Autenticacion;

public class CambiarContrasenaPruebas
{
    private const string Nueva = "Nuevo9!kQm2#Zp7";
    private const string Incorrecta = "contraseña-incorrecta-1";
    private readonly EscenarioPrueba _e = new();

    private CambiarContrasena Caso() => new(
        _e.Usuarios, _e.Sesiones, _e.Unidad, _e.Hasheador, _e.PoliticaContrasena, _e.PoliticaBloqueo, _e.Registro, _e.Reloj);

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

        Assert.Contains("distinta", resultado.Error!.Detalles!["contrasenaNueva"][0], StringComparison.Ordinal);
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
