using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Pruebas.Apoyo;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas.Autorizacion;

/// <summary>SC-001: recorre con el contrato las 15 operaciones y comprueba su protección.</summary>
public class ProteccionPorOperacionPruebas
{
    private const string RutaInicio = "/api/autenticacion/iniciar-sesion";
    private const string RutaCierre = "/api/autenticacion/cerrar-sesion";
    private const string RutaCambio = "/api/autenticacion/cambiar-contrasena";

    private static HttpRequestMessage Peticion(OperacionContrato operacion)
    {
        var ruta = operacion.Ruta.Replace("{id}", Guid.NewGuid().ToString(), StringComparison.Ordinal);
        var peticion = new HttpRequestMessage(new HttpMethod(operacion.Metodo), ruta);
        if (operacion.Metodo is "POST" or "PUT")
        {
            peticion.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        return peticion;
    }

    private static Task<HttpResponseMessage> Enviar(FabricaApi fabrica, OperacionContrato operacion, string? token)
    {
        var cliente = fabrica.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente.SendAsync(Peticion(operacion));
    }

    [Fact]
    public void El_contrato_tiene_quince_operaciones()
    {
        Assert.Equal(15, LectorContrato.Leer().Count);
    }

    [Fact]
    public async Task Sin_token_todas_responden_401_salvo_el_inicio_de_sesion()
    {
        using var fabrica = new FabricaApi();

        foreach (var operacion in LectorContrato.Leer().Where(o => o.Ruta != RutaInicio))
        {
            var respuesta = await Enviar(fabrica, operacion, null);
            Assert.True(
                respuesta.StatusCode == HttpStatusCode.Unauthorized,
                $"{operacion.Metodo} {operacion.Ruta} respondió {(int)respuesta.StatusCode} sin token.");
        }
    }

    [Fact]
    public async Task Sin_permiso_las_operaciones_con_opcion_responden_403_sin_cambios_y_las_de_solo_sesion_no()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var id = await datos.CrearUsuarioAsync("sin.permisos");
        var token = (await datos.CrearSesionAsync(id)).Token;
        var usuariosAntes = await datos.EjecutarAsync(db => db.Usuarios.CountAsync());
        var rolesAntes = await datos.EjecutarAsync(db => db.Roles.CountAsync());
        var hashAntes = await datos.EjecutarAsync(db => db.Usuarios.Select(u => u.HashContrasena + u.Activo + u.Version).ToListAsync());

        foreach (var operacion in LectorContrato.Leer().Where(o => o.OpcionMenu is not null))
        {
            var respuesta = await Enviar(fabrica, operacion, token);
            Assert.True(
                respuesta.StatusCode == HttpStatusCode.Forbidden,
                $"{operacion.Metodo} {operacion.Ruta} respondió {(int)respuesta.StatusCode} a un usuario sin permiso.");
            Assert.Equal("prohibido", (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
        }

        Assert.Equal(usuariosAntes, await datos.EjecutarAsync(db => db.Usuarios.CountAsync()));
        Assert.Equal(rolesAntes, await datos.EjecutarAsync(db => db.Roles.CountAsync()));
        Assert.Equal(hashAntes, await datos.EjecutarAsync(db => db.Usuarios.Select(u => u.HashContrasena + u.Activo + u.Version).ToListAsync()));
        var menu = LectorContrato.Leer().Single(o => o.Ruta == "/api/menu");
        Assert.Equal(HttpStatusCode.OK, (await Enviar(fabrica, menu, token)).StatusCode);
    }

    [Fact]
    public async Task Con_el_cambio_de_contrasena_pendiente_todas_responden_403_salvo_cerrar_sesion_y_cambiar_contrasena()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var sesion = await datos.CrearSesionDeAdministradorAsync(resolverCambioPendiente: false);

        // El inicio de sesión es anónimo y no depende del estado de una sesión, por lo que queda fuera.
        foreach (var operacion in LectorContrato.Leer().Where(o => o.Ruta is not (RutaInicio or RutaCierre or RutaCambio)))
        {
            var respuesta = await Enviar(fabrica, operacion, sesion.Token);
            Assert.True(
                respuesta.StatusCode == HttpStatusCode.Forbidden,
                $"{operacion.Metodo} {operacion.Ruta} respondió {(int)respuesta.StatusCode} con el cambio pendiente.");
            Assert.Equal(
                "cambio_contrasena_requerido",
                (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
        }

        var cambio = LectorContrato.Leer().Single(o => o.Ruta == RutaCambio);
        Assert.NotEqual(HttpStatusCode.Forbidden, (await Enviar(fabrica, cambio, sesion.Token)).StatusCode);
        var cierre = LectorContrato.Leer().Single(o => o.Ruta == RutaCierre);
        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(fabrica, cierre, sesion.Token)).StatusCode);
    }

    [Fact]
    public async Task Con_la_contrasena_caducada_todas_responden_403_contrasena_caducada_salvo_cerrar_sesion_y_cambiar_contrasena()
    {
        using var fabrica = new FabricaApi();
        var datos = new DatosPrueba(fabrica);
        var sesion = await datos.CrearSesionDeAdministradorAsync();
        await datos.FecharContrasenaAsync(sesion.UsuarioId, fabrica.Reloj.GetUtcNow().UtcDateTime.AddDays(-91));

        foreach (var operacion in LectorContrato.Leer().Where(o => o.Ruta is not (RutaInicio or RutaCierre or RutaCambio)))
        {
            var respuesta = await Enviar(fabrica, operacion, sesion.Token);
            Assert.True(
                respuesta.StatusCode == HttpStatusCode.Forbidden,
                $"{operacion.Metodo} {operacion.Ruta} respondió {(int)respuesta.StatusCode} con la contraseña caducada.");
            Assert.Equal(
                "contrasena_caducada",
                (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
        }

        var cambio = LectorContrato.Leer().Single(o => o.Ruta == RutaCambio);
        Assert.NotEqual(HttpStatusCode.Forbidden, (await Enviar(fabrica, cambio, sesion.Token)).StatusCode);
        var cierre = LectorContrato.Leer().Single(o => o.Ruta == RutaCierre);
        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(fabrica, cierre, sesion.Token)).StatusCode);
    }
}
