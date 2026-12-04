using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Seguridad.Api.Pruebas;

public class AutorizacionPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    private static readonly string[] TodasLasOpciones = ["Catalogos", "Operaciones", "Reportes", "Seguridad.Roles", "Seguridad.Usuarios"];

    [Fact]
    public async Task El_administrador_inicial_ve_todas_las_opciones_del_menu()
    {
        var admin = await fabrica.ClienteAdministradorAsync();

        var menu = await admin.GetFromJsonAsync<string[]>("/api/menu");

        Assert.Equal(TodasLasOpciones, menu!.Order());
    }

    [Fact]
    public async Task El_menu_solo_incluye_las_opciones_permitidas_por_los_roles_del_usuario()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes", "Catalogos");

        var menu = await usuario.Cliente.GetFromJsonAsync<string[]>("/api/menu");

        Assert.Equal(["Catalogos", "Reportes"], menu!);
    }

    [Fact]
    public async Task Sin_permiso_sobre_la_opcion_los_endpoints_de_seguridad_responden_403()
    {
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes", "Operaciones");

        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync("/api/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync($"/api/usuarios/{usuario.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync("/api/roles/opciones-menu")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await usuario.Cliente.PostAsJsonAsync("/api/usuarios", new { nombreUsuario = "x1x1x", nombreCompleto = "X", contrasenaTemporal = "Temporal#Clave123", rolesIds = Array.Empty<Guid>() })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await usuario.Cliente.PutAsJsonAsync($"/api/usuarios/{usuario.Id}/roles", new { rolesIds = Array.Empty<Guid>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.PostAsync($"/api/usuarios/{usuario.Id}/desactivar", null)).StatusCode);
    }

    [Fact]
    public async Task Cada_opcion_de_seguridad_habilita_solo_su_propio_recurso()
    {
        var gestorUsuarios = await fabrica.CrearUsuarioConAccesoAsync("Seguridad.Usuarios");
        var gestorRoles = await fabrica.CrearUsuarioConAccesoAsync("Seguridad.Roles");

        Assert.Equal(HttpStatusCode.OK, (await gestorUsuarios.Cliente.GetAsync("/api/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await gestorUsuarios.Cliente.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gestorRoles.Cliente.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await gestorRoles.Cliente.GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Los_cambios_en_los_roles_surten_efecto_de_inmediato_con_el_mismo_token()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync("/api/roles")).StatusCode);

        var edicion = await admin.PutAsJsonAsync($"/api/roles/{usuario.RolId}", new { nombre = $"Rol-{usuario.RolId:N}", opciones = new[] { "Reportes", "Seguridad.Roles" } });
        Assert.Equal(HttpStatusCode.OK, edicion.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await usuario.Cliente.GetAsync("/api/roles")).StatusCode);

        await admin.PutAsJsonAsync($"/api/roles/{usuario.RolId}", new { nombre = $"Rol-{usuario.RolId:N}", opciones = new[] { "Reportes" } });
        Assert.Equal(HttpStatusCode.Forbidden, (await usuario.Cliente.GetAsync("/api/roles")).StatusCode);
    }

    [Fact]
    public async Task Desactivar_a_un_usuario_cierra_sus_sesiones_y_le_impide_volver_a_entrar()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var usuario = await fabrica.CrearUsuarioConAccesoAsync("Reportes");

        var desactivacion = await admin.PostAsync($"/api/usuarios/{usuario.Id}/desactivar", null);

        Assert.Equal(HttpStatusCode.NoContent, desactivacion.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Cliente.GetAsync("/api/menu")).StatusCode);
        var login = await fabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/inicio-sesion",
            new { nombreUsuario = usuario.NombreUsuario, contrasena = usuario.Contrasena });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/usuarios/{usuario.Id}/activar", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await fabrica.CreateClient().PostAsJsonAsync("/api/autenticacion/inicio-sesion", new { nombreUsuario = usuario.NombreUsuario, contrasena = usuario.Contrasena })).StatusCode);
    }

    [Fact]
    public async Task Un_gestor_de_usuarios_no_puede_escalar_privilegios_ni_tocar_al_administrador()
    {
        var gestor = await fabrica.CrearUsuarioConAccesoAsync("Seguridad.Usuarios");
        var admin = await fabrica.ClienteAdministradorAsync();
        var adminId = (await admin.GetFromJsonAsync<JsonElement>("/api/usuarios?tamanoPagina=100"))
            .GetProperty("elementos").EnumerateArray().Single(u => u.GetProperty("nombreUsuario").GetString() == "admin").GetProperty("id").GetGuid();
        var rolAdministrador = (await admin.GetFromJsonAsync<JsonElement[]>("/api/roles"))!
            .Single(r => r.GetProperty("nombre").GetString() == "Administrador").GetProperty("id").GetGuid();

        var asignarseAdministrador = await gestor.Cliente.PutAsJsonAsync($"/api/usuarios/{gestor.Id}/roles", new { rolesIds = new[] { rolAdministrador } });
        var asignarAOtro = await gestor.Cliente.PostAsJsonAsync(
            "/api/usuarios",
            new { nombreUsuario = $"e{Guid.NewGuid():N}"[..12], nombreCompleto = "Escalado", contrasenaTemporal = "Temporal#Clave123", rolesIds = new[] { rolAdministrador } });
        var desactivarAdmin = await gestor.Cliente.PostAsync($"/api/usuarios/{adminId}/desactivar", null);
        var editarAdmin = await gestor.Cliente.PutAsJsonAsync($"/api/usuarios/{adminId}", new { nombreCompleto = "Hackeado" });

        Assert.Equal(HttpStatusCode.Forbidden, asignarseAdministrador.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asignarAOtro.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, desactivarAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, editarAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/usuarios/{adminId}")).StatusCode);
    }

    [Fact]
    public async Task Un_gestor_de_roles_no_puede_otorgar_opciones_que_no_posee()
    {
        var gestor = await fabrica.CrearUsuarioConAccesoAsync("Seguridad.Roles");

        var respuesta = await gestor.Cliente.PostAsJsonAsync("/api/roles", new { nombre = $"Esc-{Guid.NewGuid():N}", opciones = new[] { "Seguridad.Usuarios" } });
        var propioRol = await gestor.Cliente.PutAsJsonAsync($"/api/roles/{gestor.RolId}", new { nombre = $"Rol-{gestor.RolId:N}", opciones = new[] { "Seguridad.Roles", "Seguridad.Usuarios" } });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, propioRol.StatusCode);
    }

    [Fact]
    public async Task El_administrador_no_puede_desactivarse_a_si_mismo_ni_editar_el_rol_del_sistema()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var adminId = (await admin.GetFromJsonAsync<JsonElement>("/api/usuarios?tamanoPagina=100"))
            .GetProperty("elementos").EnumerateArray().Single(u => u.GetProperty("nombreUsuario").GetString() == "admin").GetProperty("id").GetGuid();
        var rolAdministrador = (await admin.GetFromJsonAsync<JsonElement[]>("/api/roles"))!
            .Single(r => r.GetProperty("nombre").GetString() == "Administrador");

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsync($"/api/usuarios/{adminId}/desactivar", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await admin.PutAsJsonAsync($"/api/roles/{rolAdministrador.GetProperty("id").GetGuid()}", new { nombre = "Administrador", opciones = new[] { "Reportes" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync($"/api/usuarios/{adminId}/roles", new { rolesIds = Array.Empty<Guid>() })).StatusCode);
    }
}
