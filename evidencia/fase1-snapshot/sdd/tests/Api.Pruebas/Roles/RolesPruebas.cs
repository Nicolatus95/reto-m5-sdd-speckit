using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Roles;

public class RolesPruebas : IClassFixture<FabricaApi>
{
    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public RolesPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private async Task<HttpClient> ClienteAdministradorAsync()
    {
        var sesion = await _datos.CrearSesionDeAdministradorAsync();
        return ClienteCon(sesion.Token);
    }

    private HttpClient ClienteCon(string token)
    {
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static Task<HttpResponseMessage> Crear(HttpClient cliente, string? nombre, params string[]? opciones) =>
        cliente.PostAsJsonAsync("/api/roles", new { nombre, opciones });

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Escenario_1_el_alta_responde_201_con_ubicacion_y_el_rol_aparece_en_la_consulta()
    {
        var cliente = await ClienteAdministradorAsync();

        var alta = await Crear(cliente, "Analista", OpcionesMenu.Reportes, OpcionesMenu.Catalogos);

        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var rol = await Leer(alta);
        var id = rol.GetProperty("id").GetGuid();
        Assert.EndsWith($"/api/roles/{id}", alta.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Equal("Analista", rol.GetProperty("nombre").GetString());

        var consulta = await cliente.GetAsync($"/api/roles/{id}");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        Assert.Equal(2, (await Leer(consulta)).GetProperty("opciones").GetArrayLength());

        var listado = await Leer(await cliente.GetAsync("/api/roles"));
        Assert.Contains(listado.GetProperty("elementos").EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Escenario_2_la_edicion_cambia_nombre_y_opciones_y_aplica_a_los_usuarios_del_rol()
    {
        var cliente = await ClienteAdministradorAsync();
        var id = (await Leer(await Crear(cliente, "Editable", OpcionesMenu.Reportes))).GetProperty("id").GetGuid();
        var usuario = await _datos.CrearSesionAsync(await _datos.CrearUsuarioAsync("del.rol.editable", rolesIds: [id]));

        var edicion = await cliente.PutAsJsonAsync($"/api/roles/{id}", new { nombre = "Editable 2", opciones = new[] { OpcionesMenu.Operaciones } });

        Assert.Equal(HttpStatusCode.OK, edicion.StatusCode);
        var releido = await Leer(await cliente.GetAsync($"/api/roles/{id}"));
        Assert.Equal("Editable 2", releido.GetProperty("nombre").GetString());
        Assert.Equal([OpcionesMenu.Operaciones], releido.GetProperty("opciones").EnumerateArray().Select(o => o.GetString()));
        var menu = await Leer(await ClienteCon(usuario.Token).GetAsync("/api/menu"));
        Assert.Equal([OpcionesMenu.Operaciones], menu.EnumerateArray().Select(o => o.GetProperty("codigo").GetString()));
        Assert.Contains(
            await _datos.LeerEventosAsync(),
            e => e.Accion is AccionSeguridad.AltaRol or AccionSeguridad.EdicionRol && e.ObjetivoId == id);
    }

    [Fact]
    public async Task Escenario_3_un_nombre_repetido_responde_409_sin_distinguir_mayusculas()
    {
        var cliente = await ClienteAdministradorAsync();
        await Crear(cliente, "Duplicado", OpcionesMenu.Reportes);

        var repetido = await Crear(cliente, "DUPLICADO", OpcionesMenu.Catalogos);

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal("conflicto", (await Leer(repetido)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Escenario_4_una_opcion_fuera_del_catalogo_o_una_lista_vacia_responden_400()
    {
        var cliente = await ClienteAdministradorAsync();

        var invalida = await Crear(cliente, "Invalido", OpcionesMenu.Reportes, "Inexistente");
        var vacia = await Crear(cliente, "Vacio");
        var sinNombre = await Crear(cliente, "  ", OpcionesMenu.Reportes);

        foreach (var respuesta in new[] { invalida, vacia, sinNombre })
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var cuerpo = await Leer(respuesta);
            Assert.Equal("validacion", cuerpo.GetProperty("codigo").GetString());
            Assert.True(cuerpo.GetProperty("errores").EnumerateObject().Any());
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsync("/api/roles", new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json"))).StatusCode);
    }

    [Fact]
    public async Task Escenario_5_sin_la_opcion_seguridad_roles_todas_las_operaciones_responden_403_sin_cambios()
    {
        var cliente = await ClienteAdministradorAsync();
        var id = (await Leer(await Crear(cliente, "Protegido", OpcionesMenu.Reportes))).GetProperty("id").GetGuid();
        var sinPermiso = ClienteCon((await _datos.CrearUsuarioConOpcionesAsync("sin.roles", OpcionesMenu.SeguridadUsuarios)).Token);
        var rolesAntes = await _datos.EjecutarAsync(db => db.Roles.CountAsync());

        var respuestas = new[]
        {
            await sinPermiso.GetAsync("/api/roles"),
            await sinPermiso.GetAsync($"/api/roles/{id}"),
            await Crear(sinPermiso, "Colado", OpcionesMenu.Reportes),
            await sinPermiso.PutAsJsonAsync($"/api/roles/{id}", new { nombre = "Colado", opciones = new[] { OpcionesMenu.Catalogos } }),
            await sinPermiso.GetAsync("/api/opciones-menu"),
        };

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal(rolesAntes, await _datos.EjecutarAsync(db => db.Roles.CountAsync()));
        Assert.Equal("Protegido", (await Leer(await cliente.GetAsync($"/api/roles/{id}"))).GetProperty("nombre").GetString());
    }

    [Fact]
    public async Task Sin_sesion_las_operaciones_de_roles_responden_401()
    {
        var anonimo = _fabrica.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/opciones-menu")).StatusCode);
    }

    [Fact]
    public async Task Un_rol_inexistente_responde_404_al_consultar_y_al_editar()
    {
        var cliente = await ClienteAdministradorAsync();
        var inexistente = Guid.NewGuid();

        var consulta = await cliente.GetAsync($"/api/roles/{inexistente}");
        var edicion = await cliente.PutAsJsonAsync($"/api/roles/{inexistente}", new { nombre = "X", opciones = new[] { OpcionesMenu.Reportes } });

        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
        Assert.Equal("no_encontrado", (await Leer(consulta)).GetProperty("codigo").GetString());
        Assert.Equal(HttpStatusCode.NotFound, edicion.StatusCode);
    }

    [Fact]
    public async Task El_catalogo_de_opciones_se_consulta_completo()
    {
        var cliente = await ClienteAdministradorAsync();

        var respuesta = await cliente.GetAsync("/api/opciones-menu");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var codigos = (await Leer(respuesta)).EnumerateArray().Select(o => o.GetProperty("codigo").GetString()).ToArray();
        Assert.Equivalent(OpcionesMenu.Todas, codigos);
    }

    [Fact]
    public async Task El_listado_pagina_y_valida_los_parametros()
    {
        var cliente = await ClienteAdministradorAsync();
        foreach (var nombre in new[] { "Pag A", "Pag B", "Pag C" })
        {
            await Crear(cliente, nombre, OpcionesMenu.Reportes);
        }

        var pagina = await Leer(await cliente.GetAsync("/api/roles?pagina=1&tamano=2"));

        Assert.Equal(2, pagina.GetProperty("elementos").GetArrayLength());
        Assert.Equal(1, pagina.GetProperty("pagina").GetInt32());
        Assert.Equal(2, pagina.GetProperty("tamano").GetInt32());
        Assert.True(pagina.GetProperty("total").GetInt32() >= 4);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.GetAsync("/api/roles?tamano=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.GetAsync("/api/roles?tamano=101")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.GetAsync("/api/roles?pagina=0")).StatusCode);
    }

    [Fact]
    public async Task Quitar_al_unico_administrador_su_acceso_a_seguridad_responde_409_y_no_cambia_el_rol()
    {
        var cliente = await ClienteAdministradorAsync();
        var listado = await Leer(await cliente.GetAsync("/api/roles?tamano=100"));
        var rolAdmin = listado.GetProperty("elementos").EnumerateArray().Single(r => r.GetProperty("nombre").GetString() == "Administrador");
        var id = rolAdmin.GetProperty("id").GetGuid();

        var respuesta = await cliente.PutAsJsonAsync($"/api/roles/{id}", new { nombre = "Administrador", opciones = new[] { OpcionesMenu.SeguridadUsuarios } });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        var releido = await Leer(await cliente.GetAsync($"/api/roles/{id}"));
        Assert.Equal(5, releido.GetProperty("opciones").GetArrayLength());
    }
}
