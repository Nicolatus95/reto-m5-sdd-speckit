using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Api.Pruebas.Autenticacion;

/// <summary>Pruebas de los cimientos de la Api: autenticación por token, políticas, errores y CORS.</summary>
public class CimientosApiPruebas : IClassFixture<FabricaApi>
{
    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public CimientosApiPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private HttpClient Cliente(string? token = null)
    {
        var cliente = _fabrica.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    private static async Task<JsonElement> LeerProblemaAsync(HttpResponseMessage respuesta)
    {
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task El_inicializador_crea_al_administrador_con_cambio_pendiente()
    {
        var sesion = await _datos.CrearSesionDeAdministradorAsync(resolverCambioPendiente: false);

        var respuesta = await Cliente(sesion.Token).GetAsync("/pruebas/sesion-vigente");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("cambio_contrasena_requerido", (await LeerProblemaAsync(respuesta)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Sin_token_una_accion_protegida_responde_401_no_autenticado()
    {
        var respuesta = await Cliente().GetAsync("/pruebas/sesion-cualquiera");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("no_autenticado", (await LeerProblemaAsync(respuesta)).GetProperty("codigo").GetString());
    }

    [Theory]
    [InlineData("token-inventado")]
    [InlineData("")]
    public async Task Un_token_invalido_responde_401(string token)
    {
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Bearer {token}");

        var respuesta = await cliente.GetAsync("/pruebas/sesion-cualquiera");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Una_accion_sin_atributo_nunca_queda_abierta()
    {
        var respuesta = await Cliente().GetAsync("/pruebas/sin-atributo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Una_accion_anonima_responde_sin_sesion()
    {
        Assert.Equal(HttpStatusCode.OK, (await Cliente().GetAsync("/pruebas/anonimo")).StatusCode);
    }

    [Theory]
    [InlineData(OpcionesMenu.Catalogos)]
    [InlineData(OpcionesMenu.Operaciones)]
    [InlineData(OpcionesMenu.Reportes)]
    [InlineData(OpcionesMenu.SeguridadUsuarios)]
    [InlineData(OpcionesMenu.SeguridadRoles)]
    public async Task Cada_opcion_exige_el_permiso_y_audita_el_rechazo(string opcion)
    {
        var otra = OpcionesMenu.Todas.First(o => o != opcion);
        var conPermiso = await _datos.CrearUsuarioConOpcionesAsync($"con.{opcion}".Replace("Seguridad.", "s"), opcion);
        var sinPermiso = await _datos.CrearUsuarioConOpcionesAsync($"sin.{opcion}".Replace("Seguridad.", "s"), otra);

        var permitido = await Cliente(conPermiso.Token).GetAsync($"/pruebas/opcion/{opcion}");
        var rechazado = await Cliente(sinPermiso.Token).GetAsync($"/pruebas/opcion/{opcion}");

        Assert.Equal(HttpStatusCode.OK, permitido.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rechazado.StatusCode);
        Assert.Equal("prohibido", (await LeerProblemaAsync(rechazado)).GetProperty("codigo").GetString());
        var eventos = await _datos.LeerEventosAsync();
        Assert.Contains(eventos, e =>
            e.Accion == AccionSeguridad.RechazoPorPermiso
            && e.ActorUsuarioId == sinPermiso.UsuarioId
            && e.Resultado == ResultadoSeguridad.Rechazado);
    }

    [Fact]
    public async Task El_permiso_es_la_union_de_los_roles_y_se_evalua_en_cada_peticion()
    {
        var uno = await _datos.CrearRolAsync("Union uno", OpcionesMenu.Reportes);
        var dos = await _datos.CrearRolAsync("Union dos", OpcionesMenu.Catalogos);
        var id = await _datos.CrearUsuarioAsync("union", rolesIds: [uno.Id, dos.Id]);
        var sesion = await _datos.CrearSesionAsync(id);
        var cliente = Cliente(sesion.Token);

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/opcion/Catalogos")).StatusCode);

        await _datos.EjecutarAsync(async db =>
        {
            var rol = db.Roles.Local.FirstOrDefault(r => r.Id == uno.Id)
                ?? await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstAsync(
                    Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.Include(db.Roles, r => r.OpcionesAsignadas),
                    r => r.Id == uno.Id);
            rol.Editar(rol.Nombre, [OpcionesMenu.Operaciones]);
            await db.SaveChangesAsync();
            return 0;
        });

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/pruebas/opcion/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/pruebas/opcion/Operaciones")).StatusCode);
    }

    [Fact]
    public async Task Un_error_no_controlado_responde_500_sin_detalles_internos()
    {
        var respuesta = await Cliente().GetAsync("/pruebas/error");
        var cuerpo = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Contains("error_interno", cuerpo, StringComparison.Ordinal);
        Assert.DoesNotContain("secreto", cuerpo, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", cuerpo, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", cuerpo, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ no es json")]
    [InlineData("{\"numero\": \"texto\"}")]
    public async Task Un_cuerpo_vacio_malformado_o_con_tipos_incorrectos_responde_400_validacion(string cuerpo)
    {
        var contenido = new StringContent(cuerpo, System.Text.Encoding.UTF8, "application/json");

        var respuesta = await Cliente().PostAsync("/pruebas/cuerpo", contenido);
        var texto = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = JsonSerializer.Deserialize<JsonElement>(texto);
        Assert.Equal("validacion", problema.GetProperty("codigo").GetString());
        Assert.True(problema.GetProperty("errores").EnumerateObject().Any());
        Assert.DoesNotContain("System.", texto, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", texto, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Una_ruta_inexistente_responde_404_con_codigo_a_una_sesion_valida_y_401_sin_sesion()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Cliente().GetAsync("/no-existe")).StatusCode);

        var sesion = await _datos.CrearUsuarioConOpcionesAsync("explorador");
        var respuesta = await Cliente(sesion.Token).GetAsync("/no-existe");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("no_encontrado", (await LeerProblemaAsync(respuesta)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Cors_permite_solo_el_origen_configurado()
    {
        var cliente = Cliente();

        var permitido = new HttpRequestMessage(HttpMethod.Get, "/pruebas/anonimo");
        permitido.Headers.Add("Origin", FabricaApi.OrigenPermitido);
        var ajeno = new HttpRequestMessage(HttpMethod.Get, "/pruebas/anonimo");
        ajeno.Headers.Add("Origin", "https://malicioso.test");

        var conOrigen = await cliente.SendAsync(permitido);
        var conOtro = await cliente.SendAsync(ajeno);

        Assert.True(conOrigen.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(conOtro.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
