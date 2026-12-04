using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Usuarios;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Usuarios;

public class AltaUsuarioPruebas
{
    private readonly EscenarioPrueba _e = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin");

    private AltaUsuario Caso() => new(
        _e.Usuarios, _e.Roles, _e.Unidad, _e.Hasheador, _e.PoliticaContrasena, _e.Registro, _e.Reloj);

    private static AltaUsuarioComando Comando(
        string? nombre = "carlos.perez",
        string? completo = "Carlos Pérez",
        string? contrasena = EscenarioPrueba.ContrasenaValida,
        IReadOnlyList<Guid>? roles = null) => new(nombre, completo, contrasena, roles);

    [Fact]
    public async Task Da_de_alta_un_usuario_activo_con_hash_y_sin_cambio_pendiente()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);

        var resultado = await Caso().EjecutarAsync(Comando(roles: [rol.Id]), _actor);

        Assert.True(resultado.EsExitoso);
        var usuario = Assert.Single(_e.Almacen.Usuarios);
        Assert.True(usuario.Activo);
        Assert.False(usuario.DebeCambiarContrasena);
        Assert.Equal(_e.Ahora, usuario.CreadoUtc);
        Assert.Equal(_e.Hasheador.Hashear(EscenarioPrueba.ContrasenaValida), usuario.HashContrasena);
        Assert.NotEqual(EscenarioPrueba.ContrasenaValida, usuario.HashContrasena);
        Assert.Equal([rol.Id], resultado.Valor.Roles.Select(r => r.Id));
        Assert.True(resultado.Valor.Activo);
    }

    [Fact]
    public async Task Registra_el_evento_de_alta_sin_datos_sensibles()
    {
        await Caso().EjecutarAsync(Comando(), _actor);

        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.AltaUsuario, evento.Accion);
        Assert.Equal(_actor.UsuarioId, evento.ActorUsuarioId);
        Assert.Equal(_e.Almacen.Usuarios[0].Id, evento.ObjetivoId);
        Assert.DoesNotContain(EscenarioPrueba.ContrasenaValida, evento.Detalle ?? string.Empty, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("carlos.perez")]
    [InlineData("CARLOS.PEREZ")]
    public async Task Rechaza_un_nombre_de_usuario_duplicado_sin_distinguir_mayusculas(string nuevo)
    {
        _e.CrearUsuario("Carlos.Perez");

        var resultado = await Caso().EjecutarAsync(Comando(nombre: nuevo), _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Single(_e.Almacen.Usuarios);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("con espacio")]
    [InlineData("acentuadó")]
    [InlineData("a@b")]
    [InlineData(null)]
    public async Task Rechaza_un_formato_de_nombre_de_usuario_invalido(string? nombre)
    {
        var resultado = await Caso().EjecutarAsync(Comando(nombre: nombre), _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("nombreUsuario"));
    }

    [Fact]
    public async Task Rechaza_un_nombre_de_usuario_de_mas_de_50_caracteres()
    {
        var resultado = await Caso().EjecutarAsync(Comando(nombre: new string('a', 51)), _actor);

        Assert.True(resultado.Error!.Detalles!.ContainsKey("nombreUsuario"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Rechaza_un_nombre_completo_vacio(string? completo)
    {
        var resultado = await Caso().EjecutarAsync(Comando(completo: completo), _actor);

        Assert.True(resultado.Error!.Detalles!.ContainsKey("nombreCompleto"));
    }

    [Fact]
    public async Task Rechaza_un_nombre_completo_de_mas_de_150_caracteres()
    {
        var resultado = await Caso().EjecutarAsync(
            Comando(completo: new string('a', Usuario.LongitudMaximaNombreCompleto + 1)), _actor);

        Assert.True(resultado.Error!.Detalles!.ContainsKey("nombreCompleto"));
    }

    [Theory]
    [InlineData("corta1!A")]
    [InlineData("todaenminusculas1!")]
    [InlineData("carlos.perez.A1!xyz")]
    [InlineData(null)]
    public async Task Rechaza_una_contrasena_que_incumple_la_politica(string? contrasena)
    {
        var resultado = await Caso().EjecutarAsync(Comando(contrasena: contrasena), _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("contrasenaInicial"));
        Assert.Empty(_e.Almacen.Usuarios);
    }

    [Fact]
    public async Task Rechaza_roles_inexistentes_y_no_crea_el_usuario()
    {
        var inexistente = Guid.NewGuid();

        var resultado = await Caso().EjecutarAsync(Comando(roles: [inexistente]), _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Contains(inexistente.ToString(), resultado.Error.Detalles!["rolesIds"][0], StringComparison.Ordinal);
        Assert.Empty(_e.Almacen.Usuarios);
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Los_roles_repetidos_se_asignan_una_sola_vez()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);

        var resultado = await Caso().EjecutarAsync(Comando(roles: [rol.Id, rol.Id]), _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Single(resultado.Valor.Roles);
    }

    [Fact]
    public async Task El_resultado_no_expone_la_contrasena()
    {
        var resultado = await Caso().EjecutarAsync(Comando(), _actor);

        Assert.DoesNotContain(EscenarioPrueba.ContrasenaValida, resultado.Valor.ToString(), StringComparison.Ordinal);
    }
}
