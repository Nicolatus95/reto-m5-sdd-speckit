using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;

namespace Api.Pruebas.Usuarios;

/// <summary>
/// FR-031 y FR-032 dependen del número de administradores, así que cada prueba usa su propia aplicación y base de datos.
/// </summary>
public class AdministracionProtegidaPruebas
{
    private static HttpClient ClienteCon(FabricaApi fabrica, string token)
    {
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    [Fact]
    public async Task Un_usuario_no_puede_desactivarse_a_si_mismo_ni_quitarse_el_ultimo_acceso_de_administracion()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var sesionAdmin = await datos.CrearSesionDeAdministradorAsync();
        var cliente = ClienteCon(fabrica, sesionAdmin.Token);

        var autodesactivacion = await cliente.PutAsJsonAsync(
            $"/api/usuarios/{sesionAdmin.UsuarioId}", new { nombreCompleto = "Administrador", activo = false });
        var sinRoles = await cliente.PutAsJsonAsync(
            $"/api/usuarios/{sesionAdmin.UsuarioId}/roles", new { rolesIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.Conflict, autodesactivacion.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sinRoles.StatusCode);
        var admin = await (await cliente.GetAsync($"/api/usuarios/{sesionAdmin.UsuarioId}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(admin.GetProperty("activo").GetBoolean());
        Assert.Single(admin.GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task Se_puede_desactivar_a_un_administrador_si_queda_otro_y_al_ultimo_no()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var sesionAdmin = await datos.CrearSesionDeAdministradorAsync();
        var rolSeguridad = await datos.CrearRolAsync(
            "Seguridad completa", OpcionesMenu.SeguridadUsuarios, OpcionesMenu.SeguridadRoles);
        var segundoId = await datos.CrearUsuarioAsync("segundo.admin", rolesIds: [rolSeguridad.Id]);
        var segundo = await datos.CrearSesionAsync(segundoId);
        var cliente = ClienteCon(fabrica, segundo.Token);

        var desactivaAlPrimero = await cliente.PutAsJsonAsync(
            $"/api/usuarios/{sesionAdmin.UsuarioId}", new { nombreCompleto = "Administrador", activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivaAlPrimero.StatusCode);

        var quitaAlUltimo = await cliente.PutAsJsonAsync(
            $"/api/usuarios/{segundoId}/roles", new { rolesIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.Conflict, quitaAlUltimo.StatusCode);
    }

    [Fact]
    public async Task Un_administrador_con_el_acceso_repartido_en_dos_roles_cuenta_y_quitar_uno_de_ellos_lo_rechaza_si_es_el_ultimo()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var sesionAdmin = await datos.CrearSesionDeAdministradorAsync();
        var soloUsuarios = await datos.CrearRolAsync("Solo usuarios", OpcionesMenu.SeguridadUsuarios);
        var soloRoles = await datos.CrearRolAsync("Solo roles", OpcionesMenu.SeguridadRoles);
        var repartidoId = await datos.CrearUsuarioAsync("repartido", rolesIds: [soloUsuarios.Id, soloRoles.Id]);
        var repartido = ClienteCon(fabrica, (await datos.CrearSesionAsync(repartidoId)).Token);
        var desactivaAlAdministrador = await repartido.PutAsJsonAsync(
            $"/api/usuarios/{sesionAdmin.UsuarioId}", new { nombreCompleto = "Administrador", activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivaAlAdministrador.StatusCode);

        var quitaUnRol = await repartido.PutAsJsonAsync(
            $"/api/usuarios/{repartidoId}/roles", new { rolesIds = new[] { soloUsuarios.Id } });

        Assert.Equal(HttpStatusCode.Conflict, quitaUnRol.StatusCode);
    }
}
