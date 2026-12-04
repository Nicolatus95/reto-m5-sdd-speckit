using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Autenticacion;

public class ValidarSesionPruebas
{
    private readonly EscenarioPrueba _e = new();

    private ValidarSesion Caso() =>
        new(_e.Sesiones, _e.Usuarios, _e.Unidad, _e.Tokens, _e.PoliticaSesion, _e.PoliticaVigenciaContrasena, _e.Reloj);

    [Fact]
    public async Task Una_sesion_valida_devuelve_los_datos_del_usuario()
    {
        var usuario = _e.CrearUsuario("carlos", debeCambiarContrasena: true);
        var (sesion, token) = _e.AbrirSesion(usuario);

        var resultado = await Caso().EjecutarAsync(token);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(usuario.Id, resultado.Valor.UsuarioId);
        Assert.Equal(sesion.Id, resultado.Valor.SesionId);
        Assert.True(resultado.Valor.DebeCambiarContrasena);
    }

    [Fact]
    public async Task Distingue_la_caducidad_del_indicador_de_cambio_pendiente()
    {
        var conIndicador = _e.CrearUsuario("marta", debeCambiarContrasena: true);
        var caducado = _e.CrearUsuario("carlos", contrasenaCambiadaUtc: _e.Ahora.AddDays(-91));
        var ambos = _e.CrearUsuario("diana", debeCambiarContrasena: true, contrasenaCambiadaUtc: _e.Ahora.AddDays(-91));
        var vigente = _e.CrearUsuario("elena");

        var porIndicador = (await Caso().EjecutarAsync(_e.AbrirSesion(conIndicador).Token)).Valor;
        var porCaducidad = (await Caso().EjecutarAsync(_e.AbrirSesion(caducado).Token)).Valor;
        var porAmbos = (await Caso().EjecutarAsync(_e.AbrirSesion(ambos).Token)).Valor;
        var sinCambio = (await Caso().EjecutarAsync(_e.AbrirSesion(vigente).Token)).Valor;

        Assert.True(porIndicador.DebeCambiarContrasena);
        Assert.False(porIndicador.ContrasenaCaducada);
        Assert.True(porCaducidad.DebeCambiarContrasena);
        Assert.True(porCaducidad.ContrasenaCaducada);
        Assert.True(porAmbos.DebeCambiarContrasena);
        Assert.True(porAmbos.ContrasenaCaducada);
        Assert.False(sinCambio.DebeCambiarContrasena);
        Assert.False(sinCambio.ContrasenaCaducada);
    }

    [Fact]
    public async Task Una_sesion_abierta_queda_limitada_cuando_su_contrasena_caduca_despues()
    {
        var usuario = _e.CrearUsuario("carlos", contrasenaCambiadaUtc: _e.Ahora.AddDays(-90).AddMinutes(10));
        var (_, token) = _e.AbrirSesion(usuario);

        var antes = (await Caso().EjecutarAsync(token)).Valor;
        _e.Reloj.Advance(TimeSpan.FromMinutes(20));
        var despues = (await Caso().EjecutarAsync(token)).Valor;

        Assert.False(antes.DebeCambiarContrasena);
        Assert.False(antes.ContrasenaCaducada);
        Assert.True(despues.DebeCambiarContrasena);
        Assert.True(despues.ContrasenaCaducada);
    }

    [Fact]
    public async Task Un_token_desconocido_no_autentica()
    {
        var resultado = await Caso().EjecutarAsync("token-inventado");

        Assert.Equal("no_autenticado", resultado.Error?.Codigo);
    }

    [Fact]
    public async Task Vence_por_inactividad()
    {
        var (_, token) = _e.AbrirSesion(_e.CrearUsuario("carlos"));

        _e.Reloj.Advance(TimeSpan.FromMinutes(30));

        Assert.False((await Caso().EjecutarAsync(token)).EsExitoso);
    }

    [Fact]
    public async Task Vence_por_duracion_absoluta_aunque_haya_actividad()
    {
        var (_, token) = _e.AbrirSesion(_e.CrearUsuario("carlos"));

        for (var i = 0; i < 18; i++)
        {
            _e.Reloj.Advance(TimeSpan.FromMinutes(29));
            if (!(await Caso().EjecutarAsync(token)).EsExitoso)
            {
                Assert.True(_e.Ahora >= _e.Almacen.Sesiones[0].ExpiraUtc);
                return;
            }
        }

        Assert.Fail("La sesión debió vencer por duración absoluta.");
    }

    [Fact]
    public async Task Una_sesion_cerrada_no_autentica()
    {
        var (sesion, token) = _e.AbrirSesion(_e.CrearUsuario("carlos"));
        sesion.Cerrar(MotivoCierreSesion.CierreVoluntario, _e.Ahora);

        Assert.False((await Caso().EjecutarAsync(token)).EsExitoso);
    }

    [Fact]
    public async Task Un_usuario_desactivado_no_autentica()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (_, token) = _e.AbrirSesion(usuario);
        usuario.Desactivar();

        Assert.False((await Caso().EjecutarAsync(token)).EsExitoso);
    }

    [Fact]
    public async Task Actualiza_la_actividad_a_lo_sumo_una_vez_por_minuto()
    {
        var (sesion, token) = _e.AbrirSesion(_e.CrearUsuario("carlos"));
        var inicio = sesion.UltimaActividadUtc;

        _e.Reloj.Advance(TimeSpan.FromSeconds(30));
        await Caso().EjecutarAsync(token);
        Assert.Equal(inicio, sesion.UltimaActividadUtc);
        Assert.Equal(0, _e.Almacen.Guardados);

        _e.Reloj.Advance(TimeSpan.FromSeconds(30));
        await Caso().EjecutarAsync(token);
        Assert.Equal(_e.Ahora, sesion.UltimaActividadUtc);
        Assert.Equal(1, _e.Almacen.Guardados);
    }
}
