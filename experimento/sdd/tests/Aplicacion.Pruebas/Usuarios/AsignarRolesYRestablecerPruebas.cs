using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Usuarios;
using Dominio.Constantes;
using Dominio.Entidades;

namespace Aplicacion.Pruebas.Usuarios;

public class AsignarRolesYRestablecerPruebas
{
    private readonly EscenarioPrueba _e = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin");

    private AsignarRolesAUsuario Asignar() => new(_e.Usuarios, _e.Roles, _e.Unidad, _e.Protector, _e.Registro, _e.Reloj);

    private RestablecerContrasena Restablecer() => new(
        _e.Usuarios, _e.Sesiones, _e.Unidad, _e.Hasheador, _e.PoliticaContrasena, _e.PoliticaHistorialContrasena, _e.Registro, _e.Reloj);

    [Fact]
    public async Task Reemplaza_el_conjunto_de_roles_y_registra_el_evento()
    {
        var a = _e.CrearRol("A", OpcionesMenu.Reportes);
        var b = _e.CrearRol("B", OpcionesMenu.Catalogos);
        var c = _e.CrearRol("C", OpcionesMenu.Operaciones);
        var usuario = _e.CrearUsuario("carlos", roles: [a, b]);
        _e.CrearAdministrador();

        var resultado = await Asignar().EjecutarAsync(usuario.Id, [b.Id, c.Id], _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equivalent(new[] { b.Id, c.Id }, usuario.Roles.Select(r => r.Id));
        Assert.Equivalent(new[] { b.Id, c.Id }, resultado.Valor.Roles.Select(r => r.Id));
        Assert.Equal(AccionSeguridad.AsignacionRoles, Assert.Single(_e.Almacen.Eventos).Accion);
    }

    [Fact]
    public async Task Una_lista_vacia_retira_todos_los_roles()
    {
        var usuario = _e.CrearUsuario("carlos", roles: _e.CrearRol("A", OpcionesMenu.Reportes));
        _e.CrearAdministrador();

        var resultado = await Asignar().EjecutarAsync(usuario.Id, [], _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Empty(usuario.Roles);
    }

    [Fact]
    public async Task Rechaza_una_lista_nula_un_rol_inexistente_y_un_usuario_inexistente()
    {
        var usuario = _e.CrearUsuario("carlos");

        Assert.Equal(TipoError.Validacion, (await Asignar().EjecutarAsync(usuario.Id, null, _actor)).Error!.Tipo);
        Assert.Equal(TipoError.Validacion, (await Asignar().EjecutarAsync(usuario.Id, [Guid.NewGuid()], _actor)).Error!.Tipo);
        var rol = _e.CrearRol("A", OpcionesMenu.Reportes);
        Assert.Equal(TipoError.NoEncontrado, (await Asignar().EjecutarAsync(Guid.NewGuid(), [rol.Id], _actor)).Error!.Tipo);
    }

    [Fact]
    public async Task Rechaza_y_revierte_si_deja_al_sistema_sin_administrador()
    {
        var rolAdmin = _e.CrearRolAdministrador();
        var unico = _e.CrearUsuario("unico", roles: rolAdmin);

        var resultado = await Asignar().EjecutarAsync(unico.Id, [], _actor);

        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Equal([rolAdmin.Id], unico.Roles.Select(r => r.Id));
        Assert.Empty(_e.Almacen.Eventos);
    }

    [Fact]
    public async Task Restablecer_pone_la_contrasena_temporal_exige_el_cambio_y_cierra_las_sesiones()
    {
        var usuario = _e.CrearUsuario("carlos");
        var (sesion, _) = _e.AbrirSesion(usuario);
        const string temporal = "Tmp9!zQw4#Rt8";

        var resultado = await Restablecer().EjecutarAsync(usuario.Id, temporal, _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(_e.Hasheador.Hashear(temporal), usuario.HashContrasena);
        Assert.True(usuario.DebeCambiarContrasena);
        Assert.Equal(MotivoCierreSesion.ContrasenaRestablecida, sesion.MotivoCierre);
        var evento = Assert.Single(_e.Almacen.Eventos);
        Assert.Equal(AccionSeguridad.RestablecimientoContrasena, evento.Accion);
        Assert.DoesNotContain(temporal, evento.Detalle ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Restablecer_rechaza_una_temporal_reciente_con_el_error_en_contrasena_temporal()
    {
        var usuario = _e.CrearUsuario("carlos");
        _e.Reloj.Advance(TimeSpan.FromDays(1));
        await Restablecer().EjecutarAsync(usuario.Id, "Tmp1!zQw4#Rt8", _actor);
        var hashAntes = usuario.HashContrasena;

        var conLaActual = await Restablecer().EjecutarAsync(usuario.Id, "Tmp1!zQw4#Rt8", _actor);
        var conLaAnterior = await Restablecer().EjecutarAsync(usuario.Id, EscenarioPrueba.ContrasenaValida, _actor);

        Assert.Equal(TipoError.Validacion, conLaActual.Error!.Tipo);
        Assert.True(conLaActual.Error.Detalles!.ContainsKey("contrasenaTemporal"));
        Assert.True(conLaAnterior.Error!.Detalles!.ContainsKey("contrasenaTemporal"));
        Assert.Equal(hashAntes, usuario.HashContrasena);
    }

    [Fact]
    public async Task Restablecer_con_una_temporal_nueva_activa_el_cambio_pendiente()
    {
        var usuario = _e.CrearUsuario("carlos");

        var resultado = await Restablecer().EjecutarAsync(usuario.Id, "Tmp2!zQw4#Rt8", _actor);

        Assert.True(resultado.EsExitoso);
        Assert.True(usuario.DebeCambiarContrasena);
    }

    [Fact]
    public async Task Restablecer_actualiza_la_fecha_y_mueve_la_anterior_al_historial()
    {
        var usuario = _e.CrearUsuario("carlos");
        var hashAnterior = usuario.HashContrasena;
        _e.Reloj.Advance(TimeSpan.FromDays(3));

        var resultado = await Restablecer().EjecutarAsync(usuario.Id, "Tmp9!zQw4#Rt8", _actor);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(_e.Ahora, usuario.ContrasenaCambiadaUtc);
        var anterior = Assert.Single(usuario.HistorialContrasenas);
        Assert.Equal(hashAnterior, anterior.HashContrasena);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("corta1!A")]
    [InlineData("carlos-A1!xyzqw")]
    public async Task Rechaza_una_temporal_que_incumple_la_politica_sin_modificar_nada(string? temporal)
    {
        var usuario = _e.CrearUsuario("carlos");
        var hashAntes = usuario.HashContrasena;

        var resultado = await Restablecer().EjecutarAsync(usuario.Id, temporal, _actor);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.True(resultado.Error.Detalles!.ContainsKey("contrasenaTemporal"));
        Assert.Equal(hashAntes, usuario.HashContrasena);
        Assert.False(usuario.DebeCambiarContrasena);
    }

    [Fact]
    public async Task Restablecer_a_un_usuario_inexistente_devuelve_no_encontrado()
    {
        var resultado = await Restablecer().EjecutarAsync(Guid.NewGuid(), EscenarioPrueba.ContrasenaValida, _actor);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error!.Tipo);
    }
}
