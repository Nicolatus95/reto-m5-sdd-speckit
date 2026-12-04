using System.Net;
using System.Net.Http.Json;
using Api.Pruebas.Apoyo;

namespace Api.Pruebas.Seguridad;

/// <summary>SC-006 y SC-007 por HTTP. Cada prueba usa su propia aplicación porque modifica el reloj y el estado de bloqueo.</summary>
public class BloqueoPruebas
{
    private const string Ruta = "/api/autenticacion/iniciar-sesion";

    private static Task<HttpResponseMessage> Entrar(FabricaApi fabrica, string usuario, string contrasena) =>
        fabrica.CreateClient().PostAsJsonAsync(Ruta, new { nombreUsuario = usuario, contrasena });

    private static async Task FallarAsync(FabricaApi fabrica, string usuario, int veces)
    {
        for (var i = 0; i < veces; i++)
        {
            await Entrar(fabrica, usuario, "incorrecta-1");
        }
    }

    [Fact]
    public async Task SC_006_cinco_fallos_bloquean_la_cuenta_incluso_con_la_contrasena_correcta_hasta_los_15_minutos()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("bloqueable");

        await FallarAsync(fabrica, "bloqueable", 5);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Entrar(fabrica, "bloqueable", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
        fabrica.Reloj.Advance(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Entrar(fabrica, "bloqueable", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
        fabrica.Reloj.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(HttpStatusCode.OK, (await Entrar(fabrica, "bloqueable", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
    }

    [Fact]
    public async Task Cuatro_fallos_no_bloquean_y_un_exito_reinicia_el_contador()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("casi.bloqueado");

        await FallarAsync(fabrica, "casi.bloqueado", 4);
        Assert.Equal(HttpStatusCode.OK, (await Entrar(fabrica, "casi.bloqueado", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
        await FallarAsync(fabrica, "casi.bloqueado", 4);

        Assert.Equal(HttpStatusCode.OK, (await Entrar(fabrica, "casi.bloqueado", DatosPrueba.ContrasenaPorDefecto)).StatusCode);
    }

    [Fact]
    public async Task SC_007_el_rechazo_por_bloqueo_es_identico_al_de_una_contrasena_incorrecta_o_un_usuario_inexistente()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        await datos.CrearUsuarioAsync("idéntico".Replace('é', 'e'));
        var incorrecta = await Entrar(fabrica, "identico", "incorrecta-1");
        await FallarAsync(fabrica, "identico", 4);

        var bloqueado = await Entrar(fabrica, "identico", DatosPrueba.ContrasenaPorDefecto);
        var inexistente = await Entrar(fabrica, "no.existe", "incorrecta-1");

        var cuerpoIncorrecta = await incorrecta.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, bloqueado.StatusCode);
        Assert.Equal(cuerpoIncorrecta, await bloqueado.Content.ReadAsStringAsync());
        Assert.Equal(cuerpoIncorrecta, await inexistente.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task El_bloqueo_no_cierra_las_sesiones_ya_abiertas()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("con.sesion");
        var sesion = await datos.CrearSesionAsync(id);

        await FallarAsync(fabrica, "con.sesion", 5);

        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", sesion.Token);
        Assert.NotEqual(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/menu")).StatusCode);
    }
}
