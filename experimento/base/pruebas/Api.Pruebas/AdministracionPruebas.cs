using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Seguridad.Api.Pruebas;

public class AdministracionDeUsuariosPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    private static string NombreNuevo() => $"u{Guid.NewGuid():N}"[..14];

    private static object NuevoUsuario(string nombre, Guid[]? roles = null) =>
        new { nombreUsuario = nombre, nombreCompleto = "Persona de Prueba", contrasenaTemporal = "Temporal#Clave123", rolesIds = roles ?? [] };

    [Fact]
    public async Task Alta_consulta_edicion_y_listado_de_usuarios()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var nombre = NombreNuevo();

        var alta = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(nombre.ToUpperInvariant()));
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var creado = await alta.LeerJsonAsync();
        var id = creado.GetProperty("id").GetGuid();
        Assert.Equal(nombre, creado.GetProperty("nombreUsuario").GetString());
        Assert.True(creado.GetProperty("activo").GetBoolean());
        Assert.True(creado.GetProperty("requiereCambioContrasena").GetBoolean());
        Assert.NotNull(alta.Headers.Location);

        var consulta = await admin.GetFromJsonAsync<JsonElement>($"/api/usuarios/{id}");
        Assert.Equal(nombre, consulta.GetProperty("nombreUsuario").GetString());

        var edicion = await admin.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Nombre Editado" });
        Assert.Equal("Nombre Editado", (await edicion.LeerJsonAsync()).GetProperty("nombreCompleto").GetString());

        var lista = await admin.GetFromJsonAsync<JsonElement>("/api/usuarios?pagina=1&tamanoPagina=100");
        Assert.Contains(lista.GetProperty("elementos").EnumerateArray(), u => u.GetProperty("id").GetGuid() == id);
        Assert.True(lista.GetProperty("total").GetInt32() >= 2);
    }

    [Fact]
    public async Task Las_respuestas_de_usuarios_nunca_exponen_hashes_ni_contrasenas()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var alta = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(NombreNuevo()));
        var cuerpo = await alta.Content.ReadAsStringAsync();
        var lista = await (await admin.GetAsync("/api/usuarios")).Content.ReadAsStringAsync();

        foreach (var texto in new[] { cuerpo, lista })
        {
            Assert.DoesNotContain("hash", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("pbkdf2", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Temporal#Clave123", texto);
        }
    }

    [Fact]
    public async Task El_nombre_de_usuario_duplicado_da_409()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var nombre = NombreNuevo();
        await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(nombre));

        var repetido = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(nombre.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
    }

    [Theory]
    [InlineData("ab", "Temporal#Clave123")]
    [InlineData("nombre con espacios", "Temporal#Clave123")]
    [InlineData("valido123", "debil")]
    public async Task Los_datos_invalidos_dan_400(string nombre, string contrasena)
    {
        var admin = await fabrica.ClienteAdministradorAsync();

        var respuesta = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new { nombreUsuario = nombre, nombreCompleto = "X", contrasenaTemporal = contrasena, rolesIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_rol_inexistente_da_400_y_un_usuario_inexistente_da_404()
    {
        var admin = await fabrica.ClienteAdministradorAsync();

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(NombreNuevo(), [Guid.NewGuid()]))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/usuarios/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"/api/usuarios/{Guid.NewGuid()}", new { nombreCompleto = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/usuarios/{Guid.NewGuid()}/desactivar", null)).StatusCode);
    }

    [Fact]
    public async Task La_paginacion_rechaza_limites_invalidos()
    {
        var admin = await fabrica.ClienteAdministradorAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/usuarios?pagina=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/usuarios?tamanoPagina=1000")).StatusCode);
    }

    [Fact]
    public async Task Un_usuario_puede_tener_varios_roles_y_sus_permisos_son_la_union()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var rolA = await CrearRolAsync(admin, "Reportes");
        var rolB = await CrearRolAsync(admin, "Catalogos", "Operaciones");
        var nombre = NombreNuevo();
        var alta = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario(nombre, [rolA]));
        var id = (await alta.LeerJsonAsync()).GetProperty("id").GetGuid();

        var asignacion = await admin.PutAsJsonAsync($"/api/usuarios/{id}/roles", new { rolesIds = new[] { rolA, rolB } });

        Assert.Equal(HttpStatusCode.OK, asignacion.StatusCode);
        Assert.Equal(2, (await asignacion.LeerJsonAsync()).GetProperty("roles").GetArrayLength());
        var tokenTemporal = await fabrica.ObtenerTokenAsync(nombre, "Temporal#Clave123");
        var cliente = fabrica.ClienteConToken(tokenTemporal);
        await cliente.PostAsJsonAsync("/api/autenticacion/cambio-contrasena", new { contrasenaActual = "Temporal#Clave123", contrasenaNueva = "Personal#Clave12345" });
        var menu = await fabrica.ClienteConToken(await fabrica.ObtenerTokenAsync(nombre, "Personal#Clave12345")).GetFromJsonAsync<string[]>("/api/menu");
        Assert.Equal(["Catalogos", "Operaciones", "Reportes"], menu!);
    }

    internal static async Task<Guid> CrearRolAsync(HttpClient cliente, params string[] opciones)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/roles", new { nombre = $"Rol-{Guid.NewGuid():N}", descripcion = "prueba", opciones });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.LeerJsonAsync()).GetProperty("id").GetGuid();
    }
}

public class AdministracionDeRolesPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task Alta_consulta_edicion_y_listado_de_roles()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var nombre = $"Rol-{Guid.NewGuid():N}";

        var alta = await admin.PostAsJsonAsync("/api/roles", new { nombre, descripcion = "desc", opciones = new[] { "Reportes", "Reportes", "Catalogos" } });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var creado = await alta.LeerJsonAsync();
        var id = creado.GetProperty("id").GetGuid();
        Assert.Equal(["Catalogos", "Reportes"], creado.GetProperty("opciones").EnumerateArray().Select(o => o.GetString()));

        var edicion = await admin.PutAsJsonAsync($"/api/roles/{id}", new { nombre, descripcion = "otra", opciones = new[] { "Operaciones" } });
        Assert.Equal(HttpStatusCode.OK, edicion.StatusCode);
        var consulta = await admin.GetFromJsonAsync<JsonElement>($"/api/roles/{id}");
        Assert.Equal("otra", consulta.GetProperty("descripcion").GetString());
        Assert.Equal("Operaciones", consulta.GetProperty("opciones")[0].GetString());

        var lista = await admin.GetFromJsonAsync<JsonElement[]>("/api/roles");
        Assert.Contains(lista!, r => r.GetProperty("id").GetGuid() == id);
        Assert.Contains(lista!, r => r.GetProperty("nombre").GetString() == "Administrador");
    }

    [Fact]
    public async Task Expone_el_catalogo_de_opciones_de_menu()
    {
        var admin = await fabrica.ClienteAdministradorAsync();

        var opciones = await admin.GetFromJsonAsync<string[]>("/api/roles/opciones-menu");

        Assert.Equal(["Catalogos", "Operaciones", "Reportes", "Seguridad.Roles", "Seguridad.Usuarios"], opciones!.Order());
    }

    [Fact]
    public async Task Rechaza_opciones_inexistentes_nombres_duplicados_y_datos_invalidos()
    {
        var admin = await fabrica.ClienteAdministradorAsync();
        var nombre = $"Rol-{Guid.NewGuid():N}";
        await admin.PostAsJsonAsync("/api/roles", new { nombre, opciones = new[] { "Reportes" } });

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/roles", new { nombre = "Otro", opciones = new[] { "Inexistente" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/roles", new { nombre = nombre.ToUpperInvariant(), opciones = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/roles", new { nombre = "", opciones = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/roles/{Guid.NewGuid()}")).StatusCode);
    }
}

public class ProteccionesHttpPruebas(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task Las_respuestas_incluyen_encabezados_de_seguridad_y_no_se_cachean()
    {
        var respuesta = await fabrica.CreateClient().GetAsync("/api/menu");

        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", respuesta.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-store", respuesta.Headers.GetValues("Cache-Control").Single());
        Assert.Contains("default-src 'none'", respuesta.Headers.GetValues("Content-Security-Policy").Single());
        Assert.False(respuesta.Headers.Contains("Server"));
        Assert.False(respuesta.Headers.Contains("X-Powered-By"));
    }

    [Fact]
    public async Task Los_errores_internos_no_revelan_detalles()
    {
        var respuesta = await fabrica.CreateClient().PostAsync(
            "/api/autenticacion/inicio-sesion",
            new StringContent("{", System.Text.Encoding.UTF8, "application/json"));

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("   at ", cuerpo);
        Assert.DoesNotContain("Exception", cuerpo);
    }

    [Fact]
    public async Task Cors_solo_permite_los_origenes_configurados()
    {
        var permitido = new HttpRequestMessage(HttpMethod.Options, "/api/menu");
        permitido.Headers.Add("Origin", "https://front.ejemplo.test");
        permitido.Headers.Add("Access-Control-Request-Method", "GET");
        permitido.Headers.Add("Access-Control-Request-Headers", "authorization");
        var ajeno = new HttpRequestMessage(HttpMethod.Options, "/api/menu");
        ajeno.Headers.Add("Origin", "https://malicioso.test");
        ajeno.Headers.Add("Access-Control-Request-Method", "GET");

        var respuestaPermitida = await fabrica.CreateClient().SendAsync(permitido);
        var respuestaAjena = await fabrica.CreateClient().SendAsync(ajeno);

        Assert.Equal("https://front.ejemplo.test", respuestaPermitida.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(respuestaAjena.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
