using Aplicacion.Pruebas.Dobles;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Auditoria;

public class RegistrarEventoSeguridadPruebas
{
    private readonly EscenarioPrueba _e = new();

    [Fact]
    public async Task Guarda_fecha_actor_accion_y_resultado()
    {
        var actor = Guid.NewGuid();
        var objetivo = Guid.NewGuid();

        await _e.Registro.RegistrarAsync(actor, "carlos", AccionSeguridad.AltaUsuario, ResultadoSeguridad.Exitoso, objetivo, "alta");

        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(_e.Ahora, evento.FechaUtc);
        Assert.Equal(actor, evento.ActorUsuarioId);
        Assert.Equal("carlos", evento.ActorNombreUsuario);
        Assert.Equal(AccionSeguridad.AltaUsuario, evento.Accion);
        Assert.Equal(ResultadoSeguridad.Exitoso, evento.Resultado);
        Assert.Equal(objetivo, evento.ObjetivoId);
    }

    [Fact]
    public async Task Trunca_un_detalle_de_mas_de_200_caracteres()
    {
        await _e.Registro.RegistrarAsync(null, "carlos", AccionSeguridad.InicioSesion, ResultadoSeguridad.Fallido, null, new string('x', 500));

        Assert.Equal(200, _e.Almacen.Eventos[0].Detalle!.Length);
    }

    [Theory]
    [InlineData("Una contraseña tecleada por error!")]
    [InlineData("ab")]
    [InlineData(null)]
    public async Task Usa_el_marcador_si_el_nombre_de_actor_no_cumple_el_formato(string? nombre)
    {
        await _e.Registro.RegistrarAsync(null, nombre, AccionSeguridad.InicioSesion, ResultadoSeguridad.Fallido);

        Assert.Equal("(formato inválido)", _e.Almacen.Eventos[0].ActorNombreUsuario);
    }
}
