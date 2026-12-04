using Aplicacion.Comun;
using Dominio.Entidades;
using Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas.Persistencia;

/// <summary>SC-009: dos operaciones simultáneas sobre los dos últimos administradores no pueden confirmarse ambas.</summary>
public class AdministracionConcurrentePruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly ContextoSqlite _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    private async Task<(Guid Primero, Guid Segundo)> CrearDosAdministradoresAsync()
    {
        await using var db = _sqlite.Crear();
        var uno = Usuario.Crear("admin.uno", "Uno", "h", false, Ahora);
        var dos = Usuario.Crear("admin.dos", "Dos", "h", false, Ahora);
        db.Usuarios.AddRange(uno, dos);
        await db.SaveChangesAsync();
        return (uno.Id, dos.Id);
    }

    [Fact]
    public async Task Dos_desactivaciones_simultaneas_de_los_dos_ultimos_administradores_dejan_al_menos_uno_activo()
    {
        var (primero, segundo) = await CrearDosAdministradoresAsync();
        await using var a = _sqlite.Crear();
        await using var b = _sqlite.Crear();
        var deA = await a.Usuarios.SingleAsync(u => u.Id == primero);
        var deB = await b.Usuarios.SingleAsync(u => u.Id == segundo);
        var unidadA = new UnidadDeTrabajo(a);
        var unidadB = new UnidadDeTrabajo(b);
        deA.Desactivar();
        unidadA.ProtegerAdministracion();
        deB.Desactivar();
        unidadB.ProtegerAdministracion();

        var resultadoA = await unidadA.GuardarCambiosAsync();
        var resultadoB = await unidadB.GuardarCambiosAsync();

        Assert.True(resultadoA.EsExitoso);
        Assert.Equal(TipoError.Conflicto, resultadoB.Error?.Tipo);
        await using var lectura = _sqlite.Crear();
        Assert.Equal(1, await lectura.Usuarios.CountAsync(u => u.Activo));
    }

    [Fact]
    public async Task Sin_la_fila_de_control_no_se_puede_proteger_la_administracion()
    {
        await using var db = _sqlite.Crear();
        db.ControlAdministracion.RemoveRange(db.ControlAdministracion);
        await db.SaveChangesAsync();

        Assert.Throws<InvalidOperationException>(() => new UnidadDeTrabajo(db).ProtegerAdministracion());
    }
}
