using System.Reflection;
using Api.Autenticacion;
using Api.Pruebas.Apoyo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Api.Pruebas.Autorizacion;

/// <summary>SC-001: ninguna acción de los controladores queda sin protección explícita.</summary>
public class CoberturaAutorizacionPruebas
{
    private sealed record Accion(MethodInfo Metodo, string Ruta, string VerboHttp, string? Politica, bool Anonima);

    private static IReadOnlyList<Accion> ObtenerAcciones()
    {
        var acciones = new List<Accion>();
        var controladores = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);
        foreach (var controlador in controladores)
        {
            var prefijo = controlador.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;
            foreach (var metodo in controlador.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (metodo.GetCustomAttributes<HttpMethodAttribute>().FirstOrDefault() is not { } http)
                {
                    continue;
                }

                var politica = metodo.GetCustomAttributes<AuthorizeAttribute>().Concat(controlador.GetCustomAttributes<AuthorizeAttribute>())
                    .Select(a => a.Policy)
                    .FirstOrDefault(p => p is not null);
                var anonima = metodo.GetCustomAttribute<AllowAnonymousAttribute>() is not null
                              || controlador.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                var ruta = "/" + string.Join('/', new[] { prefijo, http.Template }.Where(t => !string.IsNullOrEmpty(t))).Trim('/');
                acciones.Add(new Accion(metodo, NormalizarRuta(ruta), http.HttpMethods.Single(), politica, anonima));
            }
        }

        return acciones;
    }

    private static string NormalizarRuta(string ruta) =>
        System.Text.RegularExpressions.Regex.Replace(ruta, @"\{(\w+)(:[^}]*)?\}", "{$1}");

    [Fact]
    public void Hay_acciones_que_revisar() => Assert.NotEmpty(ObtenerAcciones());

    [Fact]
    public void Toda_accion_declara_allow_anonymous_o_una_politica()
    {
        var sinProteccion = ObtenerAcciones()
            .Where(a => !a.Anonima && string.IsNullOrEmpty(a.Politica))
            .Select(a => $"{a.Metodo.DeclaringType!.Name}.{a.Metodo.Name}")
            .ToList();

        Assert.Empty(sinProteccion);
    }

    [Fact]
    public void Solo_el_inicio_de_sesion_es_anonimo()
    {
        var anonimas = ObtenerAcciones().Where(a => a.Anonima).Select(a => (a.Ruta, a.VerboHttp)).ToList();

        Assert.Equal([("/api/autenticacion/iniciar-sesion", "POST")], anonimas);
    }

    [Fact]
    public void Cada_accion_coincide_con_el_contrato_y_su_politica_es_la_de_x_opcion_menu()
    {
        var contrato = LectorContrato.Leer().ToDictionary(o => (o.Ruta, o.Metodo));

        foreach (var accion in ObtenerAcciones())
        {
            Assert.True(
                contrato.TryGetValue((accion.Ruta, accion.VerboHttp), out var operacion),
                $"La acción {accion.VerboHttp} {accion.Ruta} no está en el contrato.");

            if (operacion!.OpcionMenu is { } codigo)
            {
                Assert.False(accion.Anonima);
                Assert.Equal(PoliticasBase.PoliticaDeOpcion(codigo), accion.Politica);
            }
            else if (operacion.SoloSesion)
            {
                Assert.False(accion.Anonima);
                Assert.Contains(accion.Politica, new[] { PoliticasBase.SesionCualquiera, PoliticasBase.SesionConContrasenaVigente });
            }
            else
            {
                Assert.True(accion.Anonima, $"{accion.VerboHttp} {accion.Ruta} debería ser anónima según el contrato.");
            }
        }
    }
}
