using Infraestructura.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas;

public sealed class ContextoSqlite : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public ContextoSqlite()
    {
        _conexion.Open();
        using var contexto = Crear();
        contexto.Database.EnsureCreated();
    }

    public SeguridadDbContext Crear() =>
        new(new DbContextOptionsBuilder<SeguridadDbContext>().UseSqlite(_conexion).Options);

    public void Dispose() => _conexion.Dispose();
}
