using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Roles;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Roles;

public class AltaRolPruebas
{
    private readonly EscenarioPrueba _e = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin");

    private AltaRol Caso() => new(_e.Roles, _e.Unidad, _e.Registro);

    [Fact]
    public async Task Da_de_alta_un_rol_valido_y_registra_el_evento()
    {
        var resultado = await Caso().EjecutarAsync(
            new SolicitudRolComando("  Consulta  ", [OpcionesMenu.Reportes, OpcionesMenu.Catalogos]), _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("Consulta", resultado.Valor.Nombre);
        Assert.Equal([OpcionesMenu.Catalogos, OpcionesMenu.Reportes], resultado.Valor.Opciones);
        Assert.Single(_e.Almacen.Roles);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.AltaRol, evento.Accion);
        Assert.Equal(ResultadoSeguridad.Exitoso, evento.Resultado);
        Assert.Equal(_actor.UsuarioId, evento.ActorUsuarioId);
        Assert.Equal(resultado.Valor.Id, evento.ObjetivoId);
    }

    [Theory]
    [InlineData("consulta")]
    [InlineData("CONSULTA")]
    [InlineData(" Consulta ")]
    public async Task Rechaza_un_nombre_duplicado_sin_distinguir_mayusculas(string nombre)
    {
        _e.CrearRol("Consulta", OpcionesMenu.Reportes);

        var resultado = await Caso().EjecutarAsync(new SolicitudRolComando(nombre, [OpcionesMenu.Catalogos]), _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Single(_e.Almacen.Roles);
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Rechaza_opciones_fuera_del_catalogo()
    {
        var resultado = await Caso().EjecutarAsync(new SolicitudRolComando("Nuevo", [OpcionesMenu.Reportes, "Inexistente"]), _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Contains("Inexistente", resultado.Error.Detalles!["opciones"][0], StringComparison.Ordinal);
        Assert.Empty(_e.Almacen.Roles);
    }

    [Theory]
    [MemberData(nameof(SolicitudesInvalidas))]
    public async Task Rechaza_solicitudes_invalidas_por_campo(SolicitudRolComando solicitud, string campo)
    {
        var resultado = await Caso().EjecutarAsync(solicitud, _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey(campo));
        Assert.Empty(_e.Almacen.Roles);
    }

    public static TheoryData<SolicitudRolComando, string> SolicitudesInvalidas() => new()
    {
        { new SolicitudRolComando(null, [OpcionesMenu.Reportes]), "nombre" },
        { new SolicitudRolComando("   ", [OpcionesMenu.Reportes]), "nombre" },
        { new SolicitudRolComando(new string('a', Rol.LongitudMaximaNombre + 1), [OpcionesMenu.Reportes]), "nombre" },
        { new SolicitudRolComando("Nuevo", null), "opciones" },
        { new SolicitudRolComando("Nuevo", []), "opciones" },
    };

    [Fact]
    public async Task Un_conflicto_al_guardar_se_devuelve_como_conflicto()
    {
        _e.Almacen.ConflictosPendientes = 1;

        var resultado = await Caso().EjecutarAsync(new SolicitudRolComando("Nuevo", [OpcionesMenu.Reportes]), _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
    }
}
