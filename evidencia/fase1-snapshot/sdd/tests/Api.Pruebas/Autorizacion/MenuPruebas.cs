using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Autorizacion;

public class MenuPruebas : IClassFixture<FabricaApi>
{
    private const string Ruta = "/api/menu";

    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public MenuPruebas(FabricaApi fabrica)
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

    private static async Task<string[]> CodigosAsync(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
        .EnumerateArray()
        .Select(o => o.GetProperty("codigo").GetString()!)
        .ToArray();

    [Fact]
    public async Task Escenario_1_el_menu_es_la_union_de_los_roles_sin_repeticiones()
    {
        var uno = await _datos.CrearRolAsync("Menu uno", OpcionesMenu.Reportes, OpcionesMenu.Catalogos);
        var dos = await _datos.CrearRolAsync("Menu dos", OpcionesMenu.Catalogos, OpcionesMenu.Operaciones);
        var sesion = await _datos.CrearSesionAsync(await _datos.CrearUsuarioAsync("menu.union", rolesIds: [uno.Id, dos.Id]));

        var respuesta = await Cliente(sesion.Token).GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equivalent(
            new[] { OpcionesMenu.Catalogos, OpcionesMenu.Operaciones, OpcionesMenu.Reportes },
            await CodigosAsync(respuesta));
    }

    [Fact]
    public async Task El_administrador_ve_las_cinco_opciones_del_catalogo()
    {
        var admin = await _datos.CrearSesionDeAdministradorAsync();

        var codigos = await CodigosAsync(await Cliente(admin.Token).GetAsync(Ruta));

        Assert.Equivalent(OpcionesMenu.Todas, codigos);
        Assert.Equal(5, codigos.Length);
    }

    [Fact]
    public async Task Escenario_3_sin_sesion_responde_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Cliente(null).GetAsync(Ruta)).StatusCode);
    }

    [Fact]
    public async Task Escenario_4_un_usuario_sin_roles_recibe_una_lista_vacia_y_no_ejecuta_operaciones_protegidas()
    {
        var sesion = await _datos.CrearSesionAsync(await _datos.CrearUsuarioAsync("menu.sinroles"));
        var cliente = Cliente(sesion.Token);

        var menu = await cliente.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.OK, menu.StatusCode);
        Assert.Empty(await CodigosAsync(menu));
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);
    }

    [Fact]
    public async Task Escenario_5_el_cambio_de_permisos_se_refleja_con_el_mismo_token()
    {
        var rol = await _datos.CrearRolAsync("Menu caliente", OpcionesMenu.Reportes);
        var sesion = await _datos.CrearSesionAsync(await _datos.CrearUsuarioAsync("menu.caliente", rolesIds: [rol.Id]));
        var cliente = Cliente(sesion.Token);
        Assert.Equal([OpcionesMenu.Reportes], await CodigosAsync(await cliente.GetAsync(Ruta)));

        await _datos.EjecutarAsync(async db =>
        {
            var actual = await db.Roles.Include(r => r.OpcionesAsignadas).SingleAsync(r => r.Id == rol.Id);
            actual.Editar(actual.Nombre, [OpcionesMenu.Catalogos]);
            await db.SaveChangesAsync();
            return 0;
        });

        Assert.Equal([OpcionesMenu.Catalogos], await CodigosAsync(await cliente.GetAsync(Ruta)));
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/opcion/Catalogos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);
    }

    [Fact]
    public async Task Con_el_cambio_de_contrasena_pendiente_el_menu_responde_403_cambio_contrasena_requerido()
    {
        var rol = await _datos.CrearRolAsync("Menu pendiente", OpcionesMenu.Reportes);
        var id = await _datos.CrearUsuarioAsync("menu.pendiente", debeCambiarContrasena: true, rolesIds: [rol.Id]);
        var sesion = await _datos.CrearSesionAsync(id);

        var respuesta = await Cliente(sesion.Token).GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("cambio_contrasena_requerido", cuerpo.GetProperty("codigo").GetString());
    }
}
