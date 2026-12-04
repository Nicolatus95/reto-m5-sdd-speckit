using Aplicacion.Autenticacion;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Autenticacion;

public class CerrarSesionPruebas
{
    private readonly EscenarioPrueba _e = new();

    private CerrarSesion Caso() => new(_e.Sesiones, _e.Unidad, _e.Registro, _e.Reloj);

    [Fact]
    public async Task Cierra_la_sesion_con_motivo_voluntario_registra_el_evento_y_deja_de_validar()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, token) = _e.AbrirSesion(usuario);

        var resultado = await Caso().EjecutarAsync(sesion.Id, usuario.Id, "carlos");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(MotivoCierreSesion.CierreVoluntario, sesion.MotivoCierre);
        Assert.Equal(_e.Ahora, sesion.CerradaUtc);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.CierreSesion, evento.Accion);
        Assert.Equal(usuario.Id, evento.ActorUsuarioId);
        var validar = new ValidarSesion(_e.Sesiones, _e.Usuarios, _e.Unidad, _e.Tokens, _e.PoliticaSesion, _e.PoliticaVigenciaContrasena, _e.Reloj);
        Assert.False((await validar.EjecutarAsync(token)).EsExitoso);
    }

    [Fact]
    public async Task No_cierra_la_sesion_de_otro_usuario()
    {
        var uno = _e.CrearUsuario("uno");
        var otro = _e.CrearUsuario("otro");
        var (sesion, _) = _e.AbrirSesion(uno);

        var resultado = await Caso().EjecutarAsync(sesion.Id, otro.Id, "otro");

        Assert.Equal(TipoError.NoAutenticado, resultado.Error!.Tipo);
        Assert.Null(sesion.CerradaUtc);
    }

    [Fact]
    public async Task Una_sesion_inexistente_devuelve_no_autenticado()
    {
        var resultado = await Caso().EjecutarAsync(Guid.NewGuid(), Guid.NewGuid(), "carlos");

        Assert.Equal(TipoError.NoAutenticado, resultado.Error!.Tipo);
    }
}
