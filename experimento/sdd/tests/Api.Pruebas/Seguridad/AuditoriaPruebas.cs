using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Pruebas.Apoyo;
using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Api.Pruebas.Seguridad;

/// <summary>SC-008 y SC-007: cada acción auditable deja un evento y ninguno contiene secretos.</summary>
public class AuditoriaPruebas
{
    private const string Temporal = "Tmp9!zQw4#Rt8";
    private const string Nueva = "Nuevo9!kQm2#Zp7";

    [Fact]
    public async Task Cada_accion_del_catalogo_deja_un_evento_con_fecha_actor_accion_y_resultado_sin_secretos()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var secretos = new List<string> { DatosPrueba.ContrasenaPorDefecto, Temporal, Nueva };
        var respuestas = new List<string>();

        async Task<HttpResponseMessage> Registrar(Task<HttpResponseMessage> tarea)
        {
            var respuesta = await tarea;
            respuestas.Add(await respuesta.Content.ReadAsStringAsync());
            return respuesta;
        }

        HttpClient Cliente(string? token)
        {
            var cliente = fabrica.CreateClient();
            if (token is not null)
            {
                cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return cliente;
        }

        var admin = await datos.CrearSesionDeAdministradorAsync();
        var a = Cliente(admin.Token);

        // Roles, usuarios y asignaciones.
        var rol = await (await Registrar(a.PostAsJsonAsync("/api/roles", new { nombre = "Auditado", opciones = new[] { OpcionesMenu.Reportes } })))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var rolId = rol.GetProperty("id").GetGuid();
        await Registrar(a.PutAsJsonAsync($"/api/roles/{rolId}", new { nombre = "Auditado 2", opciones = new[] { OpcionesMenu.Reportes, OpcionesMenu.Catalogos } }));
        var alta = await (await Registrar(a.PostAsJsonAsync(
            "/api/usuarios",
            new { nombreUsuario = "auditado", nombreCompleto = "Auditado", contrasenaInicial = DatosPrueba.ContrasenaPorDefecto, rolesIds = Array.Empty<Guid>() })))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var usuarioId = alta.GetProperty("id").GetGuid();
        await Registrar(a.PutAsJsonAsync($"/api/usuarios/{usuarioId}", new { nombreCompleto = "Auditado Editado", activo = true }));
        await Registrar(a.PutAsJsonAsync($"/api/usuarios/{usuarioId}/roles", new { rolesIds = new[] { rolId } }));
        await Registrar(a.PutAsJsonAsync($"/api/usuarios/{usuarioId}", new { nombreCompleto = "Auditado Editado", activo = false }));
        await Registrar(a.PutAsJsonAsync($"/api/usuarios/{usuarioId}", new { nombreCompleto = "Auditado Editado", activo = true }));
        await Registrar(a.PostAsJsonAsync($"/api/usuarios/{usuarioId}/restablecer-contrasena", new { contrasenaTemporal = Temporal }));

        // Sesión del usuario: inicio, cambio de contraseña, cierre, fallos y bloqueo.
        var inicio = await (await Registrar(Cliente(null).PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = "auditado", contrasena = Temporal })))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var u = Cliente(inicio.GetProperty("token").GetString());
        await Registrar(u.PostAsJsonAsync("/api/autenticacion/cambiar-contrasena", new { contrasenaActual = Temporal, contrasenaNueva = Nueva }));
        await Registrar(u.GetAsync("/api/usuarios")); // rechazo por permiso
        await Registrar(u.PostAsync("/api/autenticacion/cerrar-sesion", null));
        for (var i = 0; i < 5; i++)
        {
            await Registrar(Cliente(null).PostAsJsonAsync(
                "/api/autenticacion/iniciar-sesion", new { nombreUsuario = "auditado", contrasena = "incorrecta-1" }));
        }

        // Contraseña caducada: el acceso se acepta con la sesión limitada y queda el evento de caducidad.
        await datos.CrearUsuarioAsync(
            "caducado", contrasenaCambiadaUtc: fabrica.Reloj.GetUtcNow().UtcDateTime.AddDays(-91));
        await Registrar(Cliente(null).PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = "caducado", contrasena = DatosPrueba.ContrasenaPorDefecto }));

        var eventos = await datos.LeerEventosAsync();
        var caducidad = Assert.Single(eventos, e => e.Accion == AccionSeguridad.CaducidadContrasena);
        Assert.Equal("caducado", caducidad.ActorNombreUsuario);
        Assert.Equal(ResultadoSeguridad.Rechazado, caducidad.Resultado);
        foreach (var accion in Enum.GetValues<AccionSeguridad>())
        {
            Assert.True(eventos.Any(e => e.Accion == accion), $"No hay ningún evento para {accion}.");
        }

        Assert.All(eventos, e =>
        {
            Assert.NotEqual(default, e.FechaUtc);
            Assert.False(string.IsNullOrEmpty(e.ActorNombreUsuario));
            Assert.True(Enum.IsDefined(e.Resultado));
        });
        Assert.Equal(1, eventos.Count(e => e.Accion == AccionSeguridad.Bloqueo));

        var textoEventos = string.Join('\n', eventos.Select(e => $"{e.ActorNombreUsuario}|{e.Detalle}"));
        foreach (var secreto in secretos)
        {
            Assert.DoesNotContain(secreto, textoEventos, StringComparison.Ordinal);
            Assert.All(respuestas, r => Assert.DoesNotContain(secreto, r, StringComparison.Ordinal));
        }

        Assert.DoesNotContain("v1.", textoEventos, StringComparison.Ordinal);
        Assert.All(respuestas, r => Assert.DoesNotContain("\"hash", r, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(inicio.GetProperty("token").GetString()!, textoEventos, StringComparison.Ordinal);
        Assert.DoesNotContain(admin.Token, textoEventos, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_nombre_con_formato_invalido_se_registra_con_el_marcador_y_nunca_el_texto_presentado()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        const string presentado = "<script>alert('x')</script>";

        var respuesta = await fabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = presentado, contrasena = "Zx9!kQm2#Lp7" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        var evento = Assert.Single(await datos.LeerEventosAsync(), e => e.Accion == AccionSeguridad.InicioSesion);
        Assert.Equal(ReglaNombreUsuario.MarcadorInvalido, evento.ActorNombreUsuario);
        Assert.Equal(ResultadoSeguridad.Fallido, evento.Resultado);
        Assert.DoesNotContain("script", evento.Detalle ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Un_inicio_de_sesion_fallido_de_un_nombre_valido_conserva_ese_nombre_en_el_evento()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);

        await fabrica.CreateClient().PostAsJsonAsync(
            "/api/autenticacion/iniciar-sesion", new { nombreUsuario = "alguien.mas", contrasena = "incorrecta-1" });

        var evento = Assert.Single(await datos.LeerEventosAsync(), e => e.Accion == AccionSeguridad.InicioSesion);
        Assert.Equal("alguien.mas", evento.ActorNombreUsuario);
        Assert.Null(evento.ActorUsuarioId);
    }
}
