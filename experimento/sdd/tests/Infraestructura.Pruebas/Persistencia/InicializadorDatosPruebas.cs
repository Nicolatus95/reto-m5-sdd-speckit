using Aplicacion.Comun;
using Dominio.Constantes;
using Infraestructura.Persistencia;
using Infraestructura.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Infraestructura.Pruebas.Persistencia;

public class InicializadorDatosPruebas : IDisposable
{
    private const string Contrasena = "Zx9!kQm2#Lp7";
    private readonly ContextoSqlite _sqlite = new();
    private readonly HasheadorPbkdf2 _hasheador = new(1000);
    private readonly FakeTimeProvider _reloj = new(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));

    public void Dispose() => _sqlite.Dispose();

    private InicializadorDatos Crear(SeguridadDbContext db, string? contrasena = Contrasena) =>
        new(
            db,
            _hasheador,
            new OpcionesSeguridad { AdministradorInicial = { Contrasena = contrasena } },
            _reloj);

    [Fact]
    public async Task Crea_el_rol_administrador_y_el_usuario_inicial_con_cambio_pendiente()
    {
        await using var db = _sqlite.Crear();

        await Crear(db).EjecutarAsync();

        await using var lectura = _sqlite.Crear();
        var usuario = await lectura.Usuarios.Include(u => u.Roles).ThenInclude(r => r.OpcionesAsignadas).SingleAsync();
        Assert.Equal("admin", usuario.NombreUsuario);
        Assert.True(usuario.Activo);
        Assert.True(usuario.DebeCambiarContrasena);
        Assert.Equivalent(OpcionesMenu.Todas, usuario.Roles.Single().Opciones);
    }

    [Fact]
    public async Task El_hash_guardado_no_es_la_contrasena_en_claro_y_la_verifica()
    {
        await using var db = _sqlite.Crear();

        await Crear(db).EjecutarAsync();

        await using var lectura = _sqlite.Crear();
        var usuario = await lectura.Usuarios.SingleAsync();
        Assert.NotEqual(Contrasena, usuario.HashContrasena);
        Assert.True(_hasheador.Verificar(usuario.HashContrasena, Contrasena));
    }

    [Fact]
    public async Task Es_idempotente()
    {
        await using var db = _sqlite.Crear();
        await Crear(db).EjecutarAsync();

        await using var segunda = _sqlite.Crear();
        await Crear(segunda, contrasena: null).EjecutarAsync();

        await using var lectura = _sqlite.Crear();
        Assert.Equal(1, await lectura.Usuarios.CountAsync());
        Assert.Equal(1, await lectura.Roles.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Falla_si_no_hay_administrador_ni_contrasena_configurada(string? contrasena)
    {
        await using var db = _sqlite.Crear();

        var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(() => Crear(db, contrasena).EjecutarAsync());

        Assert.Contains("AdministradorInicial:Contrasena", excepcion.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Falla_si_la_contrasena_inicial_no_cumple_la_politica()
    {
        await using var db = _sqlite.Crear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Crear(db, "corta").EjecutarAsync());

        await using var lectura = _sqlite.Crear();
        Assert.Empty(await lectura.Usuarios.ToListAsync());
    }
}
