using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Reglas;
using Seguridad.Infraestructura.Persistencia;
using Seguridad.Infraestructura.Seguridad;

namespace Seguridad.Infraestructura.Pruebas;

public sealed class BaseSqliteEnMemoria : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public BaseSqliteEnMemoria()
    {
        _conexion.Open();
        using var contexto = NuevoContexto();
        contexto.Database.EnsureCreated();
    }

    public ContextoSeguridad NuevoContexto() =>
        new(new DbContextOptionsBuilder<ContextoSeguridad>().UseSqlite(_conexion).Options);

    public void Dispose() => _conexion.Dispose();
}

public class PersistenciaPruebas : IDisposable
{
    private readonly BaseSqliteEnMemoria _base = new();

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task Persiste_usuarios_con_roles_y_opciones_y_los_recupera()
    {
        var rol = Rol.Crear("Analista", "desc", [OpcionMenu.Reportes, OpcionMenu.SeguridadRoles]);
        var usuario = Usuario.Crear("maria", "María", "hash", DateTimeOffset.UtcNow);
        usuario.AsignarRoles([rol]);
        await using (var escritura = _base.NuevoContexto())
        {
            escritura.Usuarios.Add(usuario);
            await escritura.SaveChangesAsync();
        }

        await using var lectura = _base.NuevoContexto();
        var recuperado = await new RepositorioUsuarios(lectura).ObtenerPorIdAsync(usuario.Id, CancellationToken.None);

        Assert.NotNull(recuperado);
        Assert.Equal("Analista", Assert.Single(recuperado.Roles).Nombre);
        Assert.Equal(
            new HashSet<OpcionMenu> { OpcionMenu.Reportes, OpcionMenu.SeguridadRoles },
            recuperado.OpcionesPermitidas(DateTimeOffset.UtcNow).Count == 0 ? recuperado.OpcionesAsignadas() : recuperado.OpcionesPermitidas(DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task Persiste_la_fecha_de_cambio_y_el_historial_de_contrasenas_acotado()
    {
        var inicio = new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
        var usuario = Usuario.Crear("historial", "Historial", "hash0", inicio, requiereCambioContrasena: false);
        await using (var escritura = _base.NuevoContexto())
        {
            escritura.Usuarios.Add(usuario);
            await escritura.SaveChangesAsync();
        }

        for (var i = 1; i <= PoliticaDeHistorialDeContrasenas.Recordadas + 1; i++)
        {
            await using var contexto = _base.NuevoContexto();
            var cargado = await new RepositorioUsuarios(contexto).ObtenerPorIdAsync(usuario.Id, CancellationToken.None);
            cargado!.CambiarContrasena($"hash{i}", inicio.AddDays(i));
            await contexto.SaveChangesAsync();
        }

        await using var lectura = _base.NuevoContexto();
        var final = await new RepositorioUsuarios(lectura).ObtenerPorIdAsync(usuario.Id, CancellationToken.None);
        Assert.Equal(inicio.AddDays(PoliticaDeHistorialDeContrasenas.Recordadas + 1), final!.ContrasenaCambiadaEn);
        Assert.Equal(PoliticaDeHistorialDeContrasenas.AnterioresConservadas, final.Historial.Count);
        Assert.Equal(PoliticaDeHistorialDeContrasenas.AnterioresConservadas, await lectura.Set<ContrasenaAnterior>().CountAsync());
        Assert.DoesNotContain("hash0", final.HashesNoReutilizables());
        Assert.Contains($"hash{PoliticaDeHistorialDeContrasenas.Recordadas + 1}", final.HashesNoReutilizables());
    }

    [Fact]
    public async Task Al_borrar_un_usuario_se_borra_su_historial()
    {
        var usuario = Usuario.Crear("conhistorial", "Con historial", "hash0", DateTimeOffset.UtcNow);
        usuario.CambiarContrasena("hash1", DateTimeOffset.UtcNow);
        await using (var escritura = _base.NuevoContexto())
        {
            escritura.Usuarios.Add(usuario);
            await escritura.SaveChangesAsync();
        }

        await using var borrado = _base.NuevoContexto();
        borrado.Usuarios.Remove(await borrado.Usuarios.Include(u => u.Historial).SingleAsync(u => u.Id == usuario.Id));
        await borrado.SaveChangesAsync();

        Assert.Equal(0, await borrado.Set<ContrasenaAnterior>().CountAsync());
    }

    [Fact]
    public async Task Los_cambios_de_opciones_de_un_rol_se_guardan()
    {
        var rol = Rol.Crear("Editable", null, [OpcionMenu.Catalogos]);
        await using (var escritura = _base.NuevoContexto())
        {
            escritura.Roles.Add(rol);
            await escritura.SaveChangesAsync();
        }

        await using (var edicion = _base.NuevoContexto())
        {
            var cargado = await edicion.Roles.SingleAsync(r => r.Id == rol.Id);
            cargado.Editar("Editable", null, [OpcionMenu.Operaciones, OpcionMenu.Reportes]);
            await edicion.SaveChangesAsync();
        }

        await using var lectura = _base.NuevoContexto();
        var final = await lectura.Roles.SingleAsync(r => r.Id == rol.Id);
        Assert.Equal(new HashSet<OpcionMenu> { OpcionMenu.Operaciones, OpcionMenu.Reportes }, final.Opciones.ToHashSet());
    }

    [Fact]
    public async Task Un_rol_sin_opciones_se_guarda_y_se_lee_vacio()
    {
        await using (var escritura = _base.NuevoContexto())
        {
            escritura.Roles.Add(Rol.Crear("Vacio", null, []));
            await escritura.SaveChangesAsync();
        }

        await using var lectura = _base.NuevoContexto();
        Assert.Empty((await lectura.Roles.SingleAsync(r => r.Nombre == "Vacio")).Opciones);
    }

    [Fact]
    public async Task El_nombre_de_usuario_es_unico()
    {
        await using var contexto = _base.NuevoContexto();
        contexto.Usuarios.Add(Usuario.Crear("repetido", "Uno", "h", DateTimeOffset.UtcNow));
        contexto.Usuarios.Add(Usuario.Crear("repetido", "Dos", "h", DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task El_repositorio_de_roles_compara_nombres_sin_distinguir_mayusculas()
    {
        var rol = Rol.Crear("Auditor", null, []);
        await using var contexto = _base.NuevoContexto();
        contexto.Roles.Add(rol);
        await contexto.SaveChangesAsync();
        var repositorio = new RepositorioRoles(contexto);

        Assert.True(await repositorio.ExisteNombreAsync("AUDITOR", null, CancellationToken.None));
        Assert.False(await repositorio.ExisteNombreAsync("AUDITOR", rol.Id, CancellationToken.None));
        Assert.False(await repositorio.ExisteNombreAsync("otro", null, CancellationToken.None));
    }

    [Fact]
    public async Task Las_sesiones_vigentes_excluyen_revocadas_y_expiradas()
    {
        var ahora = DateTimeOffset.UtcNow;
        var usuario = Usuario.Crear("sesiones", "S", "h", ahora);
        var vigente = Sesion.Iniciar(usuario.Id, ahora, TimeSpan.FromMinutes(30));
        var revocada = Sesion.Iniciar(usuario.Id, ahora, TimeSpan.FromMinutes(30));
        revocada.Revocar(ahora);
        var expirada = Sesion.Iniciar(usuario.Id, ahora.AddHours(-2), TimeSpan.FromMinutes(30));
        await using var contexto = _base.NuevoContexto();
        contexto.Usuarios.Add(usuario);
        contexto.Sesiones.AddRange(vigente, revocada, expirada);
        await contexto.SaveChangesAsync();

        var resultado = await new RepositorioSesiones(contexto).ObtenerVigentesDeUsuarioAsync(usuario.Id, ahora, CancellationToken.None);

        Assert.Equal(vigente.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public async Task Lista_usuarios_paginados_en_orden()
    {
        await using var contexto = _base.NuevoContexto();
        foreach (var nombre in new[] { "carla", "alberto", "beatriz" })
        {
            contexto.Usuarios.Add(Usuario.Crear(nombre, nombre, "h", DateTimeOffset.UtcNow));
        }

        await contexto.SaveChangesAsync();

        var (elementos, total) = await new RepositorioUsuarios(contexto).ListarAsync(1, 2, CancellationToken.None);

        Assert.Equal(3, total);
        Assert.Equal(["alberto", "beatriz"], elementos.Select(u => u.NombreUsuario));
    }
}

public class InicializadorBaseDatosPruebas : IDisposable
{
    private const string ContrasenaInicial = "Inicial#Clave2026";
    private readonly BaseSqliteEnMemoria _base = new();

    public void Dispose() => _base.Dispose();

    private InicializadorBaseDatos Crear(ContextoSeguridad contexto, string? contrasena) =>
        new(
            contexto,
            new HasheadorContrasenaPbkdf2(Options.Create(new OpcionesHash { Iteraciones = 10_000 })),
            Options.Create(new OpcionesAdministradorInicial { Contrasena = contrasena }),
            TimeProvider.System,
            NullLogger<InicializadorBaseDatos>.Instance);

    [Fact]
    public async Task Crea_el_rol_administrador_con_todas_las_opciones_y_el_usuario_inicial_que_debe_cambiar_la_contrasena()
    {
        await using var contexto = _base.NuevoContexto();

        await Crear(contexto, ContrasenaInicial).SembrarAsync(CancellationToken.None);

        await using var lectura = _base.NuevoContexto();
        var admin = await lectura.Usuarios.Include(u => u.Roles).SingleAsync(u => u.NombreUsuario == "admin");
        Assert.True(admin.Activo);
        Assert.True(admin.RequiereCambioContrasena);
        Assert.DoesNotContain(ContrasenaInicial, admin.HashContrasena);
        Assert.Equal(OpcionMenuExtensiones.Todas.Count, admin.OpcionesAsignadas().Count);
    }

    [Fact]
    public async Task Es_idempotente_y_no_requiere_contrasena_si_el_administrador_ya_existe()
    {
        await using (var primero = _base.NuevoContexto())
        {
            await Crear(primero, ContrasenaInicial).SembrarAsync(CancellationToken.None);
        }

        await using var segundo = _base.NuevoContexto();
        await Crear(segundo, null).SembrarAsync(CancellationToken.None);

        Assert.Equal(1, await segundo.Usuarios.CountAsync());
        Assert.Equal(1, await segundo.Roles.CountAsync());
    }

    [Fact]
    public async Task No_sobrescribe_la_contrasena_de_un_administrador_existente()
    {
        string hashOriginal;
        await using (var primero = _base.NuevoContexto())
        {
            await Crear(primero, ContrasenaInicial).SembrarAsync(CancellationToken.None);
            hashOriginal = (await primero.Usuarios.SingleAsync()).HashContrasena;
        }

        await using var segundo = _base.NuevoContexto();
        await Crear(segundo, "Otra#Contrasena2026").SembrarAsync(CancellationToken.None);

        Assert.Equal(hashOriginal, (await segundo.Usuarios.SingleAsync()).HashContrasena);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("debil")]
    public async Task Falla_si_hay_que_crear_el_administrador_sin_una_contrasena_valida(string? contrasena)
    {
        await using var contexto = _base.NuevoContexto();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Crear(contexto, contrasena).SembrarAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Restablece_las_opciones_del_rol_administrador_si_el_catalogo_cambio()
    {
        await using (var contexto = _base.NuevoContexto())
        {
            await Crear(contexto, ContrasenaInicial).SembrarAsync(CancellationToken.None);
            await contexto.Database.ExecuteSqlRawAsync("UPDATE Roles SET Opciones = 'Catalogos'");
        }

        await using var segundo = _base.NuevoContexto();
        await Crear(segundo, null).SembrarAsync(CancellationToken.None);

        await using var lectura = _base.NuevoContexto();
        Assert.Equal(OpcionMenuExtensiones.Todas.Count, (await lectura.Roles.SingleAsync()).Opciones.Count);
    }
}
