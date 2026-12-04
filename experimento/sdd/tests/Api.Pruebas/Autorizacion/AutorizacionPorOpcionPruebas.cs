using System.Net;
using System.Net.Http.Headers;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Autorizacion;

public class AutorizacionPorOpcionPruebas : IClassFixture<FabricaApi>
{
    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public AutorizacionPorOpcionPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private HttpClient Cliente(string? token)
    {
        var cliente = _fabrica.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    public static TheoryData<string> Opciones() => new(OpcionesMenu.Todas);

    [Theory]
    [MemberData(nameof(Opciones))]
    public async Task Con_permiso_200_sin_permiso_403_y_sin_sesion_401(string opcion)
    {
        var sufijo = opcion.Replace(".", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        var conPermiso = await _datos.CrearUsuarioConOpcionesAsync($"conpermiso.{sufijo}", opcion);
        var otra = OpcionesMenu.Todas.First(o => o != opcion);
        var sinPermiso = await _datos.CrearUsuarioConOpcionesAsync($"sinpermiso.{sufijo}", otra);
        var ruta = $"/pruebas/opcion/{opcion}";

        Assert.Equal(HttpStatusCode.OK, (await Cliente(conPermiso.Token).GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Cliente(sinPermiso.Token).GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Cliente(null).GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task Un_rechazo_registra_el_evento_con_actor_y_ruta_y_no_cambia_datos()
    {
        var sesion = await _datos.CrearUsuarioConOpcionesAsync("rechazado", OpcionesMenu.Reportes);
        var usuariosAntes = await _datos.EjecutarAsync(db => db.Usuarios.CountAsync());

        var respuesta = await Cliente(sesion.Token).GetAsync("/pruebas/opcion/Seguridad.Usuarios");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        var evento = Assert.Single(
            await _datos.LeerEventosAsync(),
            e => e.Accion == AccionSeguridad.RechazoPorPermiso && e.ActorUsuarioId == sesion.UsuarioId);
        Assert.Equal(ResultadoSeguridad.Rechazado, evento.Resultado);
        Assert.Equal("rechazado", evento.ActorNombreUsuario);
        Assert.Contains("/pruebas/opcion/Seguridad.Usuarios", evento.Detalle, StringComparison.Ordinal);
        Assert.Equal(usuariosAntes, await _datos.EjecutarAsync(db => db.Usuarios.CountAsync()));
    }

    [Fact]
    public async Task Un_usuario_desactivado_con_sesion_vigente_pierde_el_acceso_de_inmediato()
    {
        var sesion = await _datos.CrearUsuarioConOpcionesAsync("desactivado.luego", OpcionesMenu.Reportes);
        var cliente = Cliente(sesion.Token);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);

        await _datos.EjecutarAsync(async db =>
        {
            (await db.Usuarios.SingleAsync(u => u.Id == sesion.UsuarioId)).Desactivar();
            await db.SaveChangesAsync();
            return 0;
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);
    }
}
