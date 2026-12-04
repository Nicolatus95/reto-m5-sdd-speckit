using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Autenticacion;

public class BloqueoPruebas
{
    private const string Incorrecta = "contraseña-incorrecta-1";
    private readonly EscenarioPrueba _e = new();

    private Task<Resultado<SesionIniciada>> Entrar(string contrasena, string usuario = "carlos") =>
        new IniciarSesion(
            _e.Usuarios, _e.Sesiones, _e.Unidad, _e.Hasheador, _e.Tokens, _e.Registro, _e.PoliticaBloqueo, _e.PoliticaSesion,
            _e.PoliticaVigenciaContrasena, _e.Reloj)
            .EjecutarAsync(new IniciarSesionComando(usuario, contrasena));

    private async Task FallarVecesAsync(int veces)
    {
        for (var i = 0; i < veces; i++)
        {
            await Entrar(Incorrecta);
        }
    }

    [Fact]
    public async Task Bloquea_exactamente_al_quinto_fallo_consecutivo()
    {
        var usuario = _e.CrearUsuario("carlos");

        await FallarVecesAsync(4);
        Assert.False(usuario.EstaBloqueado(_e.Ahora));
        Assert.DoesNotContain(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);

        await FallarVecesAsync(1);

        Assert.True(usuario.EstaBloqueado(_e.Ahora));
        Assert.Equal(_e.Ahora.AddMinutes(15), usuario.BloqueadoHastaUtc);
        var bloqueo = Assert.Single(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);
        Assert.Equal(usuario.Id, bloqueo.ActorUsuarioId);
    }

    [Fact]
    public async Task Los_intentos_durante_el_bloqueo_no_cuentan_ni_lo_extienden()
    {
        var usuario = _e.CrearUsuario("carlos");
        await FallarVecesAsync(5);
        var fin = usuario.BloqueadoHastaUtc;

        _e.Reloj.Advance(TimeSpan.FromMinutes(5));
        await FallarVecesAsync(3);

        Assert.Equal(5, usuario.IntentosFallidos);
        Assert.Equal(fin, usuario.BloqueadoHastaUtc);
        Assert.Single(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);
    }

    [Fact]
    public async Task Rechaza_con_la_contrasena_correcta_y_con_el_mismo_error_generico()
    {
        _e.CrearUsuario("carlos");
        var incorrecta = await Entrar(Incorrecta);
        await FallarVecesAsync(4);

        var correctaBloqueado = await Entrar(EscenarioPrueba.ContrasenaValida);

        Assert.False(correctaBloqueado.EsExitoso);
        Assert.Equal(incorrecta.Error, correctaBloqueado.Error);
        Assert.Empty(_e.Almacen.Sesiones);
    }

    [Fact]
    public async Task Se_desbloquea_solo_a_los_15_minutos_y_el_exito_reinicia_el_contador()
    {
        var usuario = _e.CrearUsuario("carlos");
        await FallarVecesAsync(5);

        _e.Reloj.Advance(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));
        Assert.False((await Entrar(EscenarioPrueba.ContrasenaValida)).EsExitoso);

        _e.Reloj.Advance(TimeSpan.FromSeconds(1));
        Assert.True((await Entrar(EscenarioPrueba.ContrasenaValida)).EsExitoso);
        Assert.Equal(0, usuario.IntentosFallidos);
        Assert.Null(usuario.BloqueadoHastaUtc);
    }

    [Fact]
    public async Task Tras_vencer_el_bloqueo_un_fallo_empieza_una_cuenta_nueva()
    {
        var usuario = _e.CrearUsuario("carlos");
        await FallarVecesAsync(5);

        _e.Reloj.Advance(TimeSpan.FromMinutes(16));
        await FallarVecesAsync(1);

        Assert.Equal(1, usuario.IntentosFallidos);
        Assert.False(usuario.EstaBloqueado(_e.Ahora));
    }

    [Fact]
    public async Task Un_usuario_inexistente_no_tiene_estado_que_bloquear()
    {
        for (var i = 0; i < 6; i++)
        {
            await Entrar(Incorrecta, "fantasma");
        }

        Assert.DoesNotContain(_e.Almacen.Eventos, e => e.Accion == AccionSeguridad.Bloqueo);
    }

    [Fact]
    public async Task Un_conflicto_de_version_se_reintenta_y_el_conteo_queda_consistente()
    {
        var usuario = _e.CrearUsuario("carlos");
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Entrar(Incorrecta);

        Assert.Equal("credenciales_invalidas", resultado.Error!.Codigo);
        Assert.Equal(1, usuario.IntentosFallidos);
        Assert.Equal(1, _e.Almacen.Guardados);
    }

    [Fact]
    public async Task Si_los_tres_intentos_chocan_el_rechazo_sigue_siendo_generico()
    {
        _e.CrearUsuario("carlos");
        _e.Almacen.ConflictosPendientes = 3;

        var resultado = await Entrar(Incorrecta);

        Assert.Equal("credenciales_invalidas", resultado.Error!.Codigo);
        Assert.Equal(TipoError.NoAutenticado, resultado.Error.Tipo);
    }

    [Fact]
    public async Task Un_inicio_exitoso_con_conflicto_se_reintenta_y_abre_una_sola_sesion()
    {
        _e.CrearUsuario("carlos");
        await FallarVecesAsync(2);
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Entrar(EscenarioPrueba.ContrasenaValida);

        Assert.True(resultado.EsExitoso);
        Assert.Single(_e.Almacen.Sesiones);
    }
}
