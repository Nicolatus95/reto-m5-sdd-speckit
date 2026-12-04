using Aplicacion.Comun;
using Dominio.Entidades;
using Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas.Persistencia;

public class UnidadDeTrabajoPruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly ContextoSqlite _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public async Task Revierte_la_transaccion_si_el_resultado_es_fallido()
    {
        await using var db = _sqlite.Crear();
        var unidad = new UnidadDeTrabajo(db);

        var resultado = await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            db.Usuarios.Add(Usuario.Crear("carlos", "Carlos", "h", false, Ahora));
            await db.SaveChangesAsync();
            return Resultado.Fallo(Error.Conflicto("revertir"));
        });

        Assert.False(resultado.EsExitoso);
        await using var lectura = _sqlite.Crear();
        Assert.Empty(await lectura.Usuarios.ToListAsync());
    }

    [Fact]
    public async Task Confirma_la_transaccion_si_el_resultado_es_exitoso()
    {
        await using var db = _sqlite.Crear();
        var unidad = new UnidadDeTrabajo(db);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            db.Usuarios.Add(Usuario.Crear("carlos", "Carlos", "h", false, Ahora));
            await db.SaveChangesAsync();
            return Resultado.Exito();
        });

        await using var lectura = _sqlite.Crear();
        Assert.Single(await lectura.Usuarios.ToListAsync());
    }

    [Fact]
    public async Task Dos_operaciones_que_protegen_la_administracion_chocan_y_la_segunda_recibe_conflicto()
    {
        await using var a = _sqlite.Crear();
        await using var b = _sqlite.Crear();
        var unidadA = new UnidadDeTrabajo(a);
        var unidadB = new UnidadDeTrabajo(b);
        unidadA.ProtegerAdministracion();
        unidadB.ProtegerAdministracion();

        var primera = await unidadA.GuardarCambiosAsync();
        var segunda = await unidadB.GuardarCambiosAsync();

        Assert.True(primera.EsExitoso);
        Assert.Equal(TipoError.Conflicto, segunda.Error?.Tipo);
    }

    [Fact]
    public async Task Un_conflicto_de_version_se_traduce_a_un_resultado_de_conflicto()
    {
        await using (var inicial = _sqlite.Crear())
        {
            inicial.Usuarios.Add(Usuario.Crear("carlos", "Carlos", "h", false, Ahora));
            await inicial.SaveChangesAsync();
        }

        await using var a = _sqlite.Crear();
        await using var b = _sqlite.Crear();
        (await a.Usuarios.SingleAsync()).EditarNombreCompleto("Primero");
        (await b.Usuarios.SingleAsync()).EditarNombreCompleto("Segundo");

        Assert.True((await new UnidadDeTrabajo(a).GuardarCambiosAsync()).EsExitoso);
        Assert.Equal(TipoError.Conflicto, (await new UnidadDeTrabajo(b).GuardarCambiosAsync()).Error?.Tipo);
    }

    [Fact]
    public async Task Una_violacion_de_unicidad_se_traduce_a_conflicto()
    {
        await using var db = _sqlite.Crear();
        db.Roles.Add(Rol.Crear("Consulta", [Dominio.Constantes.OpcionesMenu.Reportes]));
        await db.SaveChangesAsync();
        db.Roles.Add(Rol.Crear("CONSULTA", [Dominio.Constantes.OpcionesMenu.Catalogos]));

        var resultado = await new UnidadDeTrabajo(db).GuardarCambiosAsync();

        Assert.Equal(TipoError.Conflicto, resultado.Error?.Tipo);
    }
}
