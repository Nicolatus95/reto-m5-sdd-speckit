using Seguridad.Aplicacion.Menu;
using Seguridad.Aplicacion.Sesiones;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Aplicacion.Pruebas;

public class IniciarSesionPruebas
{
    private readonly Entorno _entorno = new();

    private IniciarSesion CasoDeUso() =>
        new(_entorno.Repos, _entorno.Repos, _entorno.Hasheador, _entorno.Emisor, _entorno.Repos, _entorno.Repos, _entorno.Reloj);

    private Task<ResultadoInicioSesion> Iniciar(string usuario, string contrasena) =>
        CasoDeUso().EjecutarAsync(new ComandoIniciarSesion(usuario, contrasena, "10.0.0.1"), CancellationToken.None);

    [Fact]
    public async Task Con_credenciales_correctas_crea_una_sesion_y_devuelve_el_token()
    {
        var resultado = await Iniciar("ADMIN", Entorno.ContrasenaValida);

        var sesion = Assert.Single(_entorno.Repos.Sesiones);
        Assert.Equal($"token-{sesion.Id}", resultado.Token);
        Assert.Equal(_entorno.Administrador.Id, resultado.UsuarioId);
        Assert.Equal(Entorno.Inicio.AddMinutes(30), resultado.ExpiraEn);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.InicioSesionExitoso);
        Assert.Equal(Entorno.Inicio, _entorno.Administrador.UltimoAcceso);
    }

    [Fact]
    public async Task Indica_si_el_usuario_debe_cambiar_su_contrasena()
    {
        _entorno.AgregarUsuario("nuevo", Entorno.ContrasenaValida, [], requiereCambio: true);

        var resultado = await Iniciar("nuevo", Entorno.ContrasenaValida);

        Assert.True(resultado.RequiereCambioContrasena);
    }

    [Fact]
    public async Task Indica_que_debe_cambiar_la_contrasena_cuando_esta_caducada_y_deja_de_exigirlo_al_cambiarla()
    {
        _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, []);

        Assert.False((await Iniciar("ana", Entorno.ContrasenaValida)).RequiereCambioContrasena);

        _entorno.Reloj.Avanzar(PoliticaDeVigenciaDeContrasena.Vigencia);
        var caducada = await Iniciar("ana", Entorno.ContrasenaValida);

        Assert.True(caducada.RequiereCambioContrasena);
        Assert.False(_entorno.Repos.Usuarios.Single(u => u.NombreUsuario == "ana").RequiereCambioContrasena);
    }

    [Theory]
    [InlineData("admin", "incorrecta")]
    [InlineData("no-existe", Entorno.ContrasenaValida)]
    [InlineData("x' OR 1=1 --", "lo-que-sea")]
    [InlineData("", "")]
    public async Task Rechaza_con_el_mismo_error_generico_sin_crear_sesion(string usuario, string contrasena)
    {
        var excepcion = await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar(usuario, contrasena));

        Assert.Equal("Credenciales inválidas.", excepcion.Message);
        Assert.Empty(_entorno.Repos.Sesiones);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.InicioSesionFallido);
    }

    [Fact]
    public async Task Con_usuario_inexistente_ejecuta_una_verificacion_ficticia()
    {
        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("no-existe", "x"));

        Assert.Equal(1, _entorno.Hasheador.VerificacionesFicticias);
    }

    [Fact]
    public async Task Se_bloquea_tras_los_intentos_fallidos_y_rechaza_incluso_la_contrasena_correcta()
    {
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos; i++)
        {
            await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", "mala"));
        }

        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", Entorno.ContrasenaValida));
        Assert.Empty(_entorno.Repos.Sesiones);

        _entorno.Reloj.Avanzar(PoliticaDeBloqueo.Duracion + TimeSpan.FromSeconds(1));
        await Iniciar("admin", Entorno.ContrasenaValida);
        Assert.Single(_entorno.Repos.Sesiones);
    }

    [Fact]
    public async Task Un_intento_durante_el_bloqueo_no_lo_extiende()
    {
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos; i++)
        {
            await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", "mala"));
        }

        var hasta = _entorno.Administrador.BloqueadoHasta;
        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", "mala"));

        Assert.Equal(hasta, _entorno.Administrador.BloqueadoHasta);
    }

    [Fact]
    public async Task Un_acceso_exitoso_reinicia_los_intentos_fallidos()
    {
        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", "mala"));
        Assert.Equal(1, _entorno.Administrador.IntentosFallidos);

        await Iniciar("admin", Entorno.ContrasenaValida);

        Assert.Equal(0, _entorno.Administrador.IntentosFallidos);
    }

    [Fact]
    public async Task Rechaza_a_un_usuario_desactivado_aunque_la_contrasena_sea_correcta()
    {
        var usuario = _entorno.AgregarUsuario("baja", Entorno.ContrasenaValida, []);
        usuario.Desactivar();

        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("baja", Entorno.ContrasenaValida));
        Assert.Empty(_entorno.Repos.Sesiones);
    }

    [Fact]
    public async Task Actualiza_el_hash_cuando_esta_obsoleto_conservando_la_obligacion_de_cambio()
    {
        var usuario = _entorno.AgregarUsuario("viejo", Entorno.ContrasenaValida, [], requiereCambio: true);
        _entorno.Hasheador.HashesObsoletos = true;

        await Iniciar("viejo", Entorno.ContrasenaValida);

        Assert.True(usuario.RequiereCambioContrasena);
        Assert.Equal(_entorno.Hasheador.Hashear(Entorno.ContrasenaValida), usuario.HashContrasena);
    }

    [Fact]
    public async Task El_registro_de_auditoria_no_contiene_la_contrasena()
    {
        await Assert.ThrowsAsync<ExcepcionCredencialesInvalidas>(() => Iniciar("admin", "SecretoQueNoDebeVerse#1"));

        Assert.All(_entorno.Repos.Auditoria, e => Assert.DoesNotContain("SecretoQueNoDebeVerse", e.Detalle ?? string.Empty));
    }
}

public class SesionVigentePruebas
{
    private readonly Entorno _entorno = new();

    [Fact]
    public async Task Cerrar_sesion_la_revoca_y_deja_de_ser_valida()
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);
        var validar = new ValidarSesion(_entorno.Repos, _entorno.Repos, _entorno.Reloj);
        Assert.True(await validar.EjecutarAsync(actor.SesionId, actor.UsuarioId, CancellationToken.None));

        await new CerrarSesion(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Reloj)
            .EjecutarAsync(actor, CancellationToken.None);

        Assert.False(await validar.EjecutarAsync(actor.SesionId, actor.UsuarioId, CancellationToken.None));
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.CierreSesion);
    }

    [Fact]
    public async Task Cerrar_una_sesion_ajena_o_inexistente_no_hace_nada()
    {
        var ajena = _entorno.AgregarSesion(_entorno.Administrador);
        var otro = _entorno.AgregarUsuario("otro", Entorno.ContrasenaValida, []);
        var cerrar = new CerrarSesion(_entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Repos, _entorno.Reloj);

        await cerrar.EjecutarAsync(new(otro.Id, ajena.Id, null), CancellationToken.None);
        await cerrar.EjecutarAsync(new(otro.Id, Guid.NewGuid(), null), CancellationToken.None);

        Assert.Null(ajena.RevocadaEn);
    }

    [Fact]
    public async Task Validar_rechaza_sesion_expirada_inexistente_de_otro_usuario_o_de_usuario_inactivo()
    {
        var validar = new ValidarSesion(_entorno.Repos, _entorno.Repos, _entorno.Reloj);
        var sesion = _entorno.AgregarSesion(_entorno.Administrador);

        Assert.False(await validar.EjecutarAsync(Guid.NewGuid(), _entorno.Administrador.Id, CancellationToken.None));
        Assert.False(await validar.EjecutarAsync(sesion.Id, Guid.NewGuid(), CancellationToken.None));

        _entorno.Administrador.Desactivar();
        Assert.False(await validar.EjecutarAsync(sesion.Id, _entorno.Administrador.Id, CancellationToken.None));

        _entorno.Administrador.Activar();
        _entorno.Reloj.Avanzar(TimeSpan.FromMinutes(31));
        Assert.False(await validar.EjecutarAsync(sesion.Id, _entorno.Administrador.Id, CancellationToken.None));
    }
}

public class CambiarContrasenaPruebas
{
    private const string Nueva = "OtraContrasena#Nueva2";
    private readonly Entorno _entorno = new();

    private CambiarContrasena CasoDeUso() =>
        new(_entorno.Repos, _entorno.Repos, _entorno.Hasheador, _entorno.Repos, _entorno.Repos, _entorno.Reloj);

    [Fact]
    public async Task Cambia_el_hash_quita_la_obligacion_y_revoca_las_demas_sesiones()
    {
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, [], requiereCambio: true);
        var actual = _entorno.ActorDe(usuario);
        var otra = _entorno.AgregarSesion(usuario);

        await CasoDeUso().EjecutarAsync(actual, new(Entorno.ContrasenaValida, Nueva), CancellationToken.None);

        Assert.Equal(_entorno.Hasheador.Hashear(Nueva), usuario.HashContrasena);
        Assert.False(usuario.RequiereCambioContrasena);
        Assert.NotNull(otra.RevocadaEn);
        Assert.Null(_entorno.Repos.Sesiones.Single(s => s.Id == actual.SesionId).RevocadaEn);
        Assert.Contains(_entorno.Repos.Auditoria, e => e.Tipo == TipoEventoAuditoria.CambioContrasena);
    }

    [Fact]
    public async Task Exige_la_contrasena_actual_y_cuenta_el_intento_fallido()
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);

        await Assert.ThrowsAsync<ExcepcionDeValidacion>(
            () => CasoDeUso().EjecutarAsync(actor, new("incorrecta", Nueva), CancellationToken.None));

        Assert.Equal(1, _entorno.Administrador.IntentosFallidos);
        Assert.Equal(_entorno.Hasheador.Hashear(Entorno.ContrasenaValida), _entorno.Administrador.HashContrasena);
    }

    [Fact]
    public async Task Los_intentos_fallidos_de_cambio_bloquean_la_cuenta()
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);
        for (var i = 0; i < PoliticaDeBloqueo.IntentosMaximos; i++)
        {
            await Assert.ThrowsAsync<ExcepcionDeValidacion>(
                () => CasoDeUso().EjecutarAsync(actor, new("incorrecta", Nueva), CancellationToken.None));
        }

        await Assert.ThrowsAsync<ExcepcionOperacionNoPermitida>(
            () => CasoDeUso().EjecutarAsync(actor, new(Entorno.ContrasenaValida, Nueva), CancellationToken.None));
    }

    [Theory]
    [InlineData("corta")]
    [InlineData("sinsimbolosnimayusculas1")]
    public async Task Aplica_la_politica_de_contrasenas(string nueva)
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);

        await Assert.ThrowsAsync<ExcepcionDeValidacion>(
            () => CasoDeUso().EjecutarAsync(actor, new(Entorno.ContrasenaValida, nueva), CancellationToken.None));
    }

    [Fact]
    public async Task Rechaza_reutilizar_la_contrasena_actual()
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);

        await Assert.ThrowsAsync<ExcepcionDeValidacion>(
            () => CasoDeUso().EjecutarAsync(actor, new(Entorno.ContrasenaValida, Entorno.ContrasenaValida), CancellationToken.None));
    }

    [Fact]
    public async Task Rechaza_reutilizar_la_contrasena_actual_o_cualquiera_de_las_recordadas()
    {
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, []);
        var actor = _entorno.ActorDe(usuario);
        var contrasenas = new List<string> { Entorno.ContrasenaValida };
        for (var i = 1; i < PoliticaDeHistorialDeContrasenas.Recordadas; i++)
        {
            var nueva = $"Contrasena#Numero{i}Valida";
            await CasoDeUso().EjecutarAsync(actor, new(contrasenas[^1], nueva), CancellationToken.None);
            contrasenas.Add(nueva);
            _entorno.Reloj.Avanzar(TimeSpan.FromMinutes(1));
        }

        foreach (var recordada in contrasenas)
        {
            var excepcion = await Assert.ThrowsAsync<ExcepcionDeValidacion>(
                () => CasoDeUso().EjecutarAsync(actor, new(contrasenas[^1], recordada), CancellationToken.None));
            Assert.Contains("últimas", excepcion.Message);
        }

        Assert.Equal(_entorno.Hasheador.Hashear(contrasenas[^1]), usuario.HashContrasena);
    }

    [Fact]
    public async Task Permite_volver_a_una_contrasena_que_ya_salio_del_historial()
    {
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, []);
        var actor = _entorno.ActorDe(usuario);
        var actual = Entorno.ContrasenaValida;
        for (var i = 1; i <= PoliticaDeHistorialDeContrasenas.Recordadas; i++)
        {
            var nueva = $"Contrasena#Numero{i}Valida";
            await CasoDeUso().EjecutarAsync(actor, new(actual, nueva), CancellationToken.None);
            actual = nueva;
            _entorno.Reloj.Avanzar(TimeSpan.FromMinutes(1));
        }

        await CasoDeUso().EjecutarAsync(actor, new(actual, Entorno.ContrasenaValida), CancellationToken.None);

        Assert.Equal(_entorno.Hasheador.Hashear(Entorno.ContrasenaValida), usuario.HashContrasena);
    }

    [Fact]
    public async Task Un_intento_de_reutilizacion_no_cambia_nada_ni_cuenta_como_fallo_de_acceso()
    {
        var actor = _entorno.ActorDe(_entorno.Administrador);
        await CasoDeUso().EjecutarAsync(actor, new(Entorno.ContrasenaValida, Nueva), CancellationToken.None);
        var cambiadaEn = _entorno.Administrador.ContrasenaCambiadaEn;
        _entorno.Reloj.Avanzar(TimeSpan.FromDays(1));

        await Assert.ThrowsAsync<ExcepcionDeValidacion>(
            () => CasoDeUso().EjecutarAsync(actor, new(Nueva, Entorno.ContrasenaValida), CancellationToken.None));

        Assert.Equal(cambiadaEn, _entorno.Administrador.ContrasenaCambiadaEn);
        Assert.Equal(0, _entorno.Administrador.IntentosFallidos);
    }

    [Fact]
    public async Task Con_la_contrasena_caducada_se_puede_cambiar_y_se_recuperan_los_permisos()
    {
        var usuario = _entorno.AgregarUsuario("ana", Entorno.ContrasenaValida, [_entorno.RolReportes]);
        var actor = _entorno.ActorDe(usuario);
        var menu = new ObtenerMenuDeUsuario(_entorno.Repos, _entorno.Reloj);
        _entorno.Reloj.Avanzar(PoliticaDeVigenciaDeContrasena.Vigencia);
        Assert.Empty(await menu.EjecutarAsync(usuario.Id, CancellationToken.None));

        await CasoDeUso().EjecutarAsync(actor, new(Entorno.ContrasenaValida, Nueva), CancellationToken.None);

        Assert.Equal(["Reportes"], await menu.EjecutarAsync(usuario.Id, CancellationToken.None));
        Assert.Equal(_entorno.Reloj.GetUtcNow(), usuario.ContrasenaCambiadaEn);
    }
}
