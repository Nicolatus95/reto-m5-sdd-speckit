using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Usuarios;

public class UsuariosPruebas : IClassFixture<FabricaApi>
{
    private const string Contrasena = "Zx9!kQm2#Lp7";

    private readonly FabricaApi _fabrica;
    private readonly DatosPrueba _datos;

    public UsuariosPruebas(FabricaApi fabrica)
    {
        _fabrica = fabrica;
        _datos = new DatosPrueba(fabrica);
    }

    private async Task<HttpClient> ClienteAdministradorAsync() =>
        ClienteCon((await _datos.CrearSesionDeAdministradorAsync()).Token);

    private HttpClient ClienteCon(string? token)
    {
        var cliente = _fabrica.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    private static Task<HttpResponseMessage> Alta(HttpClient cliente, string? nombre, string contrasena = Contrasena, params Guid[] roles) =>
        cliente.PostAsJsonAsync(
            "/api/usuarios",
            new { nombreUsuario = nombre, nombreCompleto = $"Completo {nombre}", contrasenaInicial = contrasena, rolesIds = roles });

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<HttpResponseMessage> IniciarSesion(string usuario, string contrasena) =>
        await _fabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = usuario, contrasena });

    [Fact]
    public async Task Escenario_1_el_alta_responde_201_con_ubicacion_y_el_usuario_queda_activo_sin_contrasena_en_la_respuesta()
    {
        var cliente = await ClienteAdministradorAsync();

        var alta = await Alta(cliente, "nuevo.usuario");

        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var texto = await alta.Content.ReadAsStringAsync();
        var usuario = JsonSerializer.Deserialize<JsonElement>(texto);
        Assert.True(usuario.GetProperty("activo").GetBoolean());
        Assert.False(usuario.GetProperty("debeCambiarContrasena").GetBoolean());
        Assert.EndsWith(
            $"/api/usuarios/{usuario.GetProperty("id").GetGuid()}", alta.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(Contrasena, texto, StringComparison.Ordinal);
        Assert.DoesNotContain("hash", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesion("nuevo.usuario", Contrasena)).StatusCode);
    }

    [Fact]
    public async Task Escenario_2_un_nombre_repetido_responde_409_sin_distinguir_mayusculas()
    {
        var cliente = await ClienteAdministradorAsync();
        await Alta(cliente, "repetido");

        var segundo = await Alta(cliente, "REPETIDO");

        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
        Assert.Equal("conflicto", (await Leer(segundo)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Los_datos_invalidos_responden_400_con_errores_por_campo_y_sin_la_contrasena()
    {
        var cliente = await ClienteAdministradorAsync();

        var formato = await Alta(cliente, "no valido!");
        var debil = await Alta(cliente, "debil.user", "abc");
        var rolInexistente = await Alta(cliente, "rol.fantasma", Contrasena, Guid.NewGuid());

        foreach (var respuesta in new[] { formato, debil, rolInexistente })
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var texto = await respuesta.Content.ReadAsStringAsync();
            Assert.Contains("validacion", texto, StringComparison.Ordinal);
            Assert.DoesNotContain(Contrasena, texto, StringComparison.Ordinal);
        }

        Assert.True((await Leer(formato)).GetProperty("errores").TryGetProperty("nombreUsuario", out _));
        Assert.True((await Leer(debil)).GetProperty("errores").TryGetProperty("contrasenaInicial", out _));
        Assert.True((await Leer(rolInexistente)).GetProperty("errores").TryGetProperty("rolesIds", out _));
    }

    [Fact]
    public async Task Escenario_3_un_usuario_con_dos_roles_tiene_un_menu_que_es_la_union()
    {
        var cliente = await ClienteAdministradorAsync();
        var uno = await _datos.CrearRolAsync("Union A", OpcionesMenu.Reportes, OpcionesMenu.Catalogos);
        var dos = await _datos.CrearRolAsync("Union B", OpcionesMenu.Catalogos, OpcionesMenu.Operaciones);
        await Alta(cliente, "con.dos.roles", Contrasena, uno.Id, dos.Id);

        var sesion = await Leer(await IniciarSesion("con.dos.roles", Contrasena));
        var menu = await Leer(await ClienteCon(sesion.GetProperty("token").GetString()).GetAsync("/api/menu"));

        Assert.Equivalent(
            new[] { OpcionesMenu.Catalogos, OpcionesMenu.Operaciones, OpcionesMenu.Reportes },
            menu.EnumerateArray().Select(o => o.GetProperty("codigo").GetString()).ToArray());
    }

    [Fact]
    public async Task Escenario_3_la_asignacion_de_roles_reemplaza_el_conjunto_y_acepta_la_lista_vacia()
    {
        var cliente = await ClienteAdministradorAsync();
        var rol = await _datos.CrearRolAsync("Asignable", OpcionesMenu.Reportes);
        var id = (await Leer(await Alta(cliente, "asignable"))).GetProperty("id").GetGuid();

        var asignado = await cliente.PutAsJsonAsync($"/api/usuarios/{id}/roles", new { rolesIds = new[] { rol.Id } });
        var vaciado = await cliente.PutAsJsonAsync($"/api/usuarios/{id}/roles", new { rolesIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.OK, asignado.StatusCode);
        Assert.Single((await Leer(asignado)).GetProperty("roles").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, vaciado.StatusCode);
        Assert.Empty((await Leer(vaciado)).GetProperty("roles").EnumerateArray());
        var inexistente = await cliente.PutAsJsonAsync($"/api/usuarios/{id}/roles", new { rolesIds = new[] { Guid.NewGuid() } });
        Assert.Equal(HttpStatusCode.BadRequest, inexistente.StatusCode);
    }

    [Fact]
    public async Task Escenarios_4_y_5_desactivar_invalida_el_token_y_bloquea_el_acceso_y_reactivar_lo_restaura_con_sus_roles()
    {
        var cliente = await ClienteAdministradorAsync();
        var rol = await _datos.CrearRolAsync("Para desactivar", OpcionesMenu.Reportes);
        var id = (await Leer(await Alta(cliente, "desactivable", Contrasena, rol.Id))).GetProperty("id").GetGuid();
        var token = (await Leer(await IniciarSesion("desactivable", Contrasena))).GetProperty("token").GetString();
        Assert.Equal(HttpStatusCode.OK, (await ClienteCon(token).GetAsync("/api/menu")).StatusCode);

        var desactivar = await cliente.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Desactivable", activo = false });

        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);
        Assert.False((await Leer(desactivar)).GetProperty("activo").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClienteCon(token).GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesion("desactivable", Contrasena)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync($"/api/usuarios/{id}")).StatusCode);

        var reactivar = await cliente.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Desactivable", activo = true });

        var reactivado = await Leer(reactivar);
        Assert.True(reactivado.GetProperty("activo").GetBoolean());
        Assert.Single(reactivado.GetProperty("roles").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesion("desactivable", Contrasena)).StatusCode);
        Assert.Contains(
            await _datos.LeerEventosAsync(), e => e.Accion == AccionSeguridad.ReactivacionUsuario && e.ObjetivoId == id);
    }

    [Fact]
    public async Task Escenario_6_ninguna_respuesta_de_consulta_contiene_contrasena_ni_hash()
    {
        var cliente = await ClienteAdministradorAsync();
        var id = (await Leer(await Alta(cliente, "consultable"))).GetProperty("id").GetGuid();

        var individual = await (await cliente.GetAsync($"/api/usuarios/{id}")).Content.ReadAsStringAsync();
        var lista = await (await cliente.GetAsync("/api/usuarios")).Content.ReadAsStringAsync();

        foreach (var texto in new[] { individual, lista })
        {
            Assert.DoesNotContain("hash", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("v1.", texto, StringComparison.Ordinal);
            Assert.DoesNotContain(Contrasena, texto, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Escenario_7_restablecer_la_contrasena_cierra_sesiones_y_exige_el_cambio()
    {
        var cliente = await ClienteAdministradorAsync();
        var id = (await Leer(await Alta(cliente, "olvidadizo"))).GetProperty("id").GetGuid();
        var tokenViejo = (await Leer(await IniciarSesion("olvidadizo", Contrasena))).GetProperty("token").GetString();
        const string temporal = "Tmp9!zQw4#Rt8";

        var respuesta = await cliente.PostAsJsonAsync(
            $"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = temporal });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClienteCon(tokenViejo).GetAsync("/api/menu")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesion("olvidadizo", Contrasena)).StatusCode);
        var nuevo = await Leer(await IniciarSesion("olvidadizo", temporal));
        Assert.True(nuevo.GetProperty("usuario").GetProperty("debeCambiarContrasena").GetBoolean());
        var menu = await ClienteCon(nuevo.GetProperty("token").GetString()).GetAsync("/api/menu");
        Assert.Equal(HttpStatusCode.Forbidden, menu.StatusCode);
        Assert.Equal("cambio_contrasena_requerido", (await Leer(menu)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Restablecer_con_una_contrasena_debil_responde_400_y_a_un_inexistente_404()
    {
        var cliente = await ClienteAdministradorAsync();
        var id = (await Leer(await Alta(cliente, "restablecible"))).GetProperty("id").GetGuid();

        var debil = await cliente.PostAsJsonAsync($"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = "abc" });
        var inexistente = await cliente.PostAsJsonAsync(
            $"/api/usuarios/{Guid.NewGuid()}/restablecer-contrasena", new { contrasenaTemporal = Contrasena });

        Assert.Equal(HttpStatusCode.BadRequest, debil.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [Fact]
    public async Task Escenario_8_sin_la_opcion_seguridad_usuarios_todo_responde_403_sin_cambios()
    {
        var admin = await ClienteAdministradorAsync();
        var id = (await Leer(await Alta(admin, "intocable"))).GetProperty("id").GetGuid();
        var sinPermiso = ClienteCon((await _datos.CrearUsuarioConOpcionesAsync("sin.usuarios", OpcionesMenu.SeguridadRoles)).Token);
        var usuariosAntes = await _datos.EjecutarAsync(db => db.Usuarios.CountAsync());

        var respuestas = new[]
        {
            await sinPermiso.GetAsync("/api/usuarios"),
            await sinPermiso.GetAsync($"/api/usuarios/{id}"),
            await Alta(sinPermiso, "colado"),
            await sinPermiso.PutAsJsonAsync($"/api/usuarios/{id}", new { nombreCompleto = "Hackeado", activo = false }),
            await sinPermiso.PutAsJsonAsync($"/api/usuarios/{id}/roles", new { rolesIds = Array.Empty<Guid>() }),
            await sinPermiso.PostAsJsonAsync($"/api/usuarios/{id}/restablecer-contrasena", new { contrasenaTemporal = Contrasena }),
        };

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal(usuariosAntes, await _datos.EjecutarAsync(db => db.Usuarios.CountAsync()));
        var intacto = await Leer(await admin.GetAsync($"/api/usuarios/{id}"));
        Assert.True(intacto.GetProperty("activo").GetBoolean());
        Assert.Equal("Completo intocable", intacto.GetProperty("nombreCompleto").GetString());
    }

    [Fact]
    public async Task Un_usuario_inexistente_responde_404_y_sin_sesion_401()
    {
        var cliente = await ClienteAdministradorAsync();
        var inexistente = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/usuarios/{inexistente}")).StatusCode);
        var edicion = await cliente.PutAsJsonAsync($"/api/usuarios/{inexistente}", new { nombreCompleto = "X", activo = true });
        Assert.Equal(HttpStatusCode.NotFound, edicion.StatusCode);
        var roles = await cliente.PutAsJsonAsync($"/api/usuarios/{inexistente}/roles", new { rolesIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.NotFound, roles.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClienteCon(null).GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task El_listado_pagina_y_valida_los_parametros()
    {
        var cliente = await ClienteAdministradorAsync();
        foreach (var nombre in new[] { "pag.a", "pag.b", "pag.c" })
        {
            await Alta(cliente, nombre);
        }

        var pagina = await Leer(await cliente.GetAsync("/api/usuarios?pagina=1&tamano=2"));

        Assert.Equal(2, pagina.GetProperty("elementos").GetArrayLength());
        Assert.True(pagina.GetProperty("total").GetInt32() >= 4);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.GetAsync("/api/usuarios?tamano=101")).StatusCode);
    }
}
