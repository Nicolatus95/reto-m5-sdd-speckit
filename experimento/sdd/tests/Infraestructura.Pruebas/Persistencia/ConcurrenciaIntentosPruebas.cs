using Aplicacion.Comun;
using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas.Persistencia;

public class ConcurrenciaIntentosPruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly PoliticaBloqueo _politica = new(5, TimeSpan.FromMinutes(15));
    private readonly ContextoSqlite _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    private async Task<Guid> CrearUsuarioAsync()
    {
        await using var db = _sqlite.Crear();
        var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario.Id;
    }

    [Fact]
    public async Task Dos_intentos_simultaneos_chocan_por_la_version_y_el_segundo_se_reintenta_con_el_conteo_correcto()
    {
        var id = await CrearUsuarioAsync();
        await using var a = _sqlite.Crear();
        await using var b = _sqlite.Crear();
        var deA = await a.Usuarios.SingleAsync(u => u.Id == id);
        var deB = await b.Usuarios.SingleAsync(u => u.Id == id);
        deA.RegistrarIntentoFallido(_politica, Ahora);
        deB.RegistrarIntentoFallido(_politica, Ahora);
        var unidadA = new UnidadDeTrabajo(a);
        var unidadB = new UnidadDeTrabajo(b);

        var primero = await unidadA.GuardarCambiosAsync();
        var segundo = await unidadB.GuardarCambiosAsync();

        Assert.True(primero.EsExitoso);
        Assert.Equal(TipoError.Conflicto, segundo.Error?.Tipo);

        unidadB.DescartarCambios();
        var releido = await b.Usuarios.SingleAsync(u => u.Id == id);
        releido.RegistrarIntentoFallido(_politica, Ahora);
        Assert.True((await unidadB.GuardarCambiosAsync()).EsExitoso);

        await using var lectura = _sqlite.Crear();
        var final = await lectura.Usuarios.SingleAsync(u => u.Id == id);
        Assert.Equal(2, final.IntentosFallidos);
        Assert.Equal(2, final.Version);
    }
}
