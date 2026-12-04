using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Autenticacion;

public class IniciarSesionPruebas
{
    private readonly EscenarioPrueba _e = new();

    private IniciarSesion Caso() => new(
        _e.Usuarios, _e.Sesiones, _e.Unidad, _e.Hasheador, _e.Tokens, _e.Registro, _e.PoliticaBloqueo, _e.PoliticaSesion,
        _e.PoliticaVigenciaContrasena, _e.Reloj);

    private Task<Resultado<SesionIniciada>> Entrar(string usuario, string contrasena) =>
        Caso().EjecutarAsync(new IniciarSesionComando(usuario, contrasena));

    [Fact]
    public async Task El_exito_entrega_token_y_datos_del_usuario_y_solo_guarda_el_hash()
    {
        var usuario = _e.CrearUsuario("carlos", debeCambiarContrasena: true);

        var resultado = await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.True(resultado.EsExitoso);
        var sesion = resultado.Valor;
        Assert.Equal(usuario.Id, sesion.UsuarioId);
        Assert.True(sesion.DebeCambiarContrasena);
        Assert.Equal(30, sesion.InactividadMinutos);
        Assert.Equal(_e.Ahora.AddHours(8), sesion.ExpiraAbsolutaUtc);
        var guardada = Assert.Single(_e.Almacen.Sesiones);
        Assert.NotEqual(sesion.Token, guardada.HashToken);
        Assert.Equal(_e.Tokens.Hashear(sesion.Token), guardada.HashToken);
        Assert.Equal(_e.Ahora, guardada.InicioUtc);
        Assert.Equal(_e.Ahora, guardada.UltimaActividadUtc);
    }

    [Fact]
    public async Task Con_la_contrasena_caducada_acepta_el_acceso_marca_el_cambio_y_registra_la_caducidad()
    {
        var usuario = _e.CrearUsuario("carlos", contrasenaCambiadaUtc: _e.Ahora.AddDays(-91));

        var resultado = await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor.DebeCambiarContrasena);
        Assert.True(resultado.Valor.ContrasenaCaducada);
        Assert.False(usuario.DebeCambiarContrasena);
        Assert.Contains(_e.Almacen.Eventos, e => e is
        {
            Accion: AccionSeguridad.CaducidadContrasena,
            Resultado: ResultadoSeguridad.Rechazado,
            ActorUsuarioId: var actor,
        } && actor == usuario.Id);
        Assert.Contains(_e.Almacen.Eventos, e => e is { Accion: AccionSeguridad.InicioSesion, Resultado: ResultadoSeguridad.Exitoso });
    }

    [Fact]
    public async Task En_el_limite_exacto_de_la_vigencia_la_contrasena_no_esta_caducada()
    {
        _e.CrearUsuario("carlos", contrasenaCambiadaUtc: _e.Ahora.AddDays(-90));

        var resultado = await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.False(resultado.Valor.ContrasenaCaducada);
        Assert.False(resultado.Valor.DebeCambiarContrasena);
        Assert.DoesNotContain(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.CaducidadContrasena);
    }

    [Fact]
    public async Task Con_el_indicador_y_la_caducidad_a_la_vez_marca_ambas_causas()
    {
        _e.CrearUsuario("carlos", debeCambiarContrasena: true, contrasenaCambiadaUtc: _e.Ahora.AddDays(-120));

        var resultado = await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.True(resultado.Valor.DebeCambiarContrasena);
        Assert.True(resultado.Valor.ContrasenaCaducada);
    }

    [Fact]
    public async Task Una_contrasena_incorrecta_sobre_un_usuario_caducado_no_revela_la_caducidad()
    {
        _e.CrearUsuario("caducado", contrasenaCambiadaUtc: _e.Ahora.AddDays(-200));
        _e.CrearUsuario("vigente");

        var sobreCaducado = await Entrar("caducado", "otra-contraseña-incorrecta");
        var sobreVigente = await Entrar("vigente", "otra-contraseña-incorrecta");

        Assert.Equal(sobreVigente.Error, sobreCaducado.Error);
        Assert.Equal("credenciales_invalidas", sobreCaducado.Error!.Codigo);
        Assert.DoesNotContain(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.CaducidadContrasena);
    }

    [Fact]
    public async Task El_rehash_no_cambia_la_fecha_de_la_contrasena()
    {
        var usuario = _e.CrearUsuario("carlos", contrasenaCambiadaUtc: _e.Ahora.AddDays(-10));
        usuario.RenovarHash(HasheadorFalso.PrefijoViejo + EscenarioPrueba.ContrasenaValida);

        await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.Equal(_e.Ahora.AddDays(-10), usuario.ContrasenaCambiadaUtc);
        Assert.Empty(usuario.HistorialContrasenas);
    }

    [Fact]
    public async Task El_nombre_de_usuario_no_distingue_mayusculas()
    {
        _e.CrearUsuario("Carlos");

        Assert.True((await Entrar("cARLOS", EscenarioPrueba.ContrasenaValida)).EsExitoso);
    }

    [Fact]
    public async Task Inexistente_incorrecta_y_desactivado_devuelven_el_mismo_error_y_verifican_siempre_un_hash()
    {
        _e.CrearUsuario("activo");
        _e.CrearUsuario("baja", activo: false);
        var errores = new List<Error>();

        foreach (var (nombre, contrasena) in new[]
                 {
                     ("fantasma", EscenarioPrueba.ContrasenaValida),
                     ("activo", "otra-contraseña-incorrecta"),
                     ("baja", EscenarioPrueba.ContrasenaValida),
                 })
        {
            var verificacionesAntes = _e.Hasheador.Verificaciones;
            var resultado = await Entrar(nombre, contrasena);

            Assert.False(resultado.EsExitoso);
            errores.Add(resultado.Error!);
            Assert.Equal(verificacionesAntes + 1, _e.Hasheador.Verificaciones);
        }

        Assert.All(errores, e => Assert.Equal(errores[0], e));
        Assert.Equal("credenciales_invalidas", errores[0].Codigo);
        Assert.Equal(TipoError.NoAutenticado, errores[0].Tipo);
        Assert.Empty(_e.Almacen.Sesiones);
    }

    [Fact]
    public async Task La_contrasena_del_hash_ficticio_no_inicia_sesion_de_un_usuario_inexistente()
    {
        var resultado = await Entrar("fantasma", "__ficticio__");

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task Registra_eventos_de_exito_y_de_fallo_con_el_motivo()
    {
        _e.CrearUsuario("carlos");

        await Entrar("carlos", "incorrecta-incorrecta");
        await Entrar("fantasma", "incorrecta-incorrecta");
        await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.Collection(
            _e.Almacen.Eventos,
            e =>
            {
                Assert.Equal(ResultadoSeguridad.Fallido, e.Resultado);
                Assert.Equal("contraseña incorrecta", e.Detalle);
            },
            e =>
            {
                Assert.Equal(ResultadoSeguridad.Fallido, e.Resultado);
                Assert.Equal("usuario inexistente", e.Detalle);
                Assert.Null(e.ActorUsuarioId);
            },
            e => Assert.Equal(ResultadoSeguridad.Exitoso, e.Resultado));
        Assert.All(_e.Almacen.Eventos, e => Assert.Equal(AccionSeguridad.InicioSesion, e.Accion));
    }

    [Fact]
    public async Task Una_contrasena_tecleada_como_usuario_no_queda_en_los_eventos()
    {
        await Entrar("Mi contraseña secreta 123!", "x");

        Assert.Equal("(formato inválido)", _e.Almacen.Eventos.Single().ActorNombreUsuario);
    }

    [Fact]
    public async Task El_quinto_fallo_bloquea_y_los_intentos_siguientes_se_rechazan_aun_con_la_contrasena_correcta()
    {
        var usuario = _e.CrearUsuario("carlos");
        for (var i = 0; i < 5; i++)
        {
            await Entrar("carlos", "incorrecta-incorrecta");
        }

        Assert.True(usuario.EstaBloqueado(_e.Ahora));
        Assert.Contains(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);
        var bloqueado = await Entrar("carlos", EscenarioPrueba.ContrasenaValida);
        Assert.Equal("credenciales_invalidas", bloqueado.Error!.Codigo);

        _e.Reloj.Advance(TimeSpan.FromMinutes(15));

        Assert.True((await Entrar("carlos", EscenarioPrueba.ContrasenaValida)).EsExitoso);
        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Fact]
    public async Task Un_inicio_exitoso_reinicia_el_conteo_de_fallos()
    {
        var usuario = _e.CrearUsuario("carlos");
        for (var i = 0; i < 4; i++)
        {
            await Entrar("carlos", "incorrecta-incorrecta");
        }

        await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Fact]
    public async Task Rehace_el_hash_si_las_iteraciones_guardadas_son_menores_y_conserva_el_cambio_pendiente()
    {
        var usuario = _e.CrearUsuario("carlos", debeCambiarContrasena: true);
        usuario.RenovarHash(HasheadorFalso.PrefijoViejo + EscenarioPrueba.ContrasenaValida);

        await Entrar("carlos", EscenarioPrueba.ContrasenaValida);

        Assert.Equal("hash:" + EscenarioPrueba.ContrasenaValida, usuario.HashContrasena);
        Assert.True(usuario.DebeCambiarContrasena);
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("carlos", null)]
    [InlineData("  ", "")]
    public async Task Rechaza_datos_vacios_con_validacion_por_campo(string? usuario, string? contrasena)
    {
        var resultado = await Entrar(usuario!, contrasena!);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.NotEmpty(resultado.Error.Detalles!);
        Assert.Equal(0, _e.Hasheador.Verificaciones);
    }

    [Fact]
    public async Task Rechaza_contrasenas_desmesuradas_sin_calcular_el_hash()
    {
        var resultado = await Entrar("carlos", new string('a', 5000));

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal(0, _e.Hasheador.Verificaciones);
    }
}
