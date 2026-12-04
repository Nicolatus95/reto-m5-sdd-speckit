using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas.Persistencia;

public class HistorialContrasenasPruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly ContextoSqlite _sqlite = new();
    private readonly PoliticaHistorialContrasena _politica = new(3);

    public void Dispose() => _sqlite.Dispose();

    private async Task<Guid> CrearUsuarioAsync()
    {
        await using var db = _sqlite.Crear();
        var usuario = Usuario.Crear("carlos", "Carlos", "h0", false, Ahora);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario.Id;
    }

    [Fact]
    public async Task Persiste_la_fecha_de_la_contrasena_del_usuario()
    {
        var id = await CrearUsuarioAsync();

        await using var lectura = _sqlite.Crear();
        var usuario = await new RepositorioUsuarios(lectura).ObtenerPorIdAsync(id);

        Assert.Equal(Ahora, usuario!.ContrasenaCambiadaUtc);
        Assert.Equal(DateTimeKind.Utc, usuario.ContrasenaCambiadaUtc.Kind);
    }

    [Fact]
    public async Task Guarda_la_contrasena_anterior_en_el_historial()
    {
        var id = await CrearUsuarioAsync();
        await using (var db = _sqlite.Crear())
        {
            var usuario = await new RepositorioUsuarios(db).ObtenerConHistorialContrasenasAsync(id);
            usuario!.EstablecerContrasena("h1", false, Ahora.AddDays(1), _politica);
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var cargado = await new RepositorioUsuarios(lectura).ObtenerConHistorialContrasenasAsync(id);

        var anterior = Assert.Single(cargado!.HistorialContrasenas);
        Assert.Equal("h0", anterior.HashContrasena);
        Assert.Equal(Ahora, anterior.EstablecidaUtc);
        Assert.Equal("h1", cargado.HashContrasena);
        Assert.Equal(Ahora.AddDays(1), cargado.ContrasenaCambiadaUtc);
    }

    [Fact]
    public async Task La_poda_persiste_y_deja_cantidad_menos_uno_filas()
    {
        var id = await CrearUsuarioAsync();
        for (var cambio = 1; cambio <= 5; cambio++)
        {
            await using var db = _sqlite.Crear();
            var usuario = await new RepositorioUsuarios(db).ObtenerConHistorialContrasenasAsync(id);
            usuario!.EstablecerContrasena($"h{cambio}", false, Ahora.AddDays(cambio), _politica);
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var filas = await lectura.Set<ContrasenaHistorica>().Where(h => h.UsuarioId == id).ToListAsync();

        Assert.Equal(2, filas.Count);
        Assert.Equal(["h3", "h4"], filas.Select(f => f.HashContrasena).Order());
    }

    [Fact]
    public async Task Obtener_por_id_no_carga_el_historial()
    {
        var id = await CrearUsuarioAsync();
        await using (var db = _sqlite.Crear())
        {
            var usuario = await new RepositorioUsuarios(db).ObtenerConHistorialContrasenasAsync(id);
            usuario!.EstablecerContrasena("h1", false, Ahora.AddDays(1), _politica);
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var usuarioSinHistorial = await new RepositorioUsuarios(lectura).ObtenerPorIdAsync(id);

        Assert.Empty(usuarioSinHistorial!.HistorialContrasenas);
    }

    [Fact]
    public async Task El_hash_del_historial_respeta_la_longitud_maxima_del_modelo()
    {
        await using var db = _sqlite.Crear();
        var propiedad = db.Model.FindEntityType(typeof(ContrasenaHistorica))!.FindProperty(nameof(ContrasenaHistorica.HashContrasena))!;

        Assert.Equal(500, propiedad.GetMaxLength());
        Assert.False(propiedad.IsNullable);
    }

    [Fact]
    public async Task La_fecha_de_la_contrasena_del_usuario_es_obligatoria()
    {
        await using var db = _sqlite.Crear();
        var propiedad = db.Model.FindEntityType(typeof(Usuario))!.FindProperty(nameof(Usuario.ContrasenaCambiadaUtc))!;

        Assert.False(propiedad.IsNullable);
    }
}
