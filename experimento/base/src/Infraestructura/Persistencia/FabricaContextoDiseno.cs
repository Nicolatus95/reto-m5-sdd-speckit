using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Seguridad.Infraestructura.Persistencia;

internal sealed class FabricaContextoDiseno : IDesignTimeDbContextFactory<ContextoSeguridad>
{
    public ContextoSeguridad CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<ContextoSeguridad>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=SeguridadDiseno;Trusted_Connection=True;")
            .Options;
        return new ContextoSeguridad(opciones);
    }
}
