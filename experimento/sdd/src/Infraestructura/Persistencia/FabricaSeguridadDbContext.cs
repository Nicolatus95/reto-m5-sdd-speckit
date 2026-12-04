using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infraestructura.Persistencia;

public class FabricaSeguridadDbContext : IDesignTimeDbContextFactory<SeguridadDbContext>
{
    public SeguridadDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<SeguridadDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SeguridadDiseno;Trusted_Connection=True")
            .Options;
        return new SeguridadDbContext(opciones);
    }
}
