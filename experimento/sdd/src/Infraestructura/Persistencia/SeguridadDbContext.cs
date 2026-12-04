using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infraestructura.Persistencia;

public class SeguridadDbContext(DbContextOptions<SeguridadDbContext> opciones) : DbContext(opciones)
{
    private const string TablaUsuarioRol = "UsuarioRol";

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<Rol> Roles => Set<Rol>();

    public DbSet<ContrasenaHistorica> ContrasenasHistoricas => Set<ContrasenaHistorica>();

    public DbSet<RolOpcion> RolesOpciones => Set<RolOpcion>();

    public DbSet<OpcionMenu> OpcionesMenu => Set<OpcionMenu>();

    public DbSet<Sesion> Sesiones => Set<Sesion>();

    public DbSet<EventoSeguridad> EventosSeguridad => Set<EventoSeguridad>();

    public DbSet<ControlAdministracion> ControlAdministracion => Set<ControlAdministracion>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ActualizarVersiones();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ActualizarVersiones();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<InstanteUtcConversor>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<InstanteUtcNulableConversor>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SeguridadDbContext).Assembly);

    private void ActualizarVersiones()
    {
        ChangeTracker.DetectChanges();
        var usuarios = new HashSet<Usuario>();
        var roles = new HashSet<Rol>();

        foreach (var entrada in ChangeTracker.Entries().ToList())
        {
            switch (entrada)
            {
                case { Entity: Usuario u, State: EntityState.Modified }:
                    usuarios.Add(u);
                    break;
                case { Entity: Rol r, State: EntityState.Modified }:
                    roles.Add(r);
                    break;
                case { Entity: RolOpcion ro, State: EntityState.Added or EntityState.Deleted }:
                    AgregarSiEstaCargado(roles, Roles.Local.FirstOrDefault(r => r.Id == ro.RolId));
                    break;
                case { Metadata.Name: TablaUsuarioRol, State: EntityState.Added or EntityState.Deleted }:
                    AgregarSiEstaCargado(usuarios, Usuarios.Local.FirstOrDefault(u => u.Id == (Guid)entrada.Property("UsuarioId").CurrentValue!));
                    break;
            }
        }

        foreach (var usuario in usuarios)
        {
            usuario.ActualizarVersion();
        }

        foreach (var rol in roles)
        {
            rol.ActualizarVersion();
        }
    }

    private static void AgregarSiEstaCargado<T>(HashSet<T> conjunto, T? entidad)
        where T : class
    {
        if (entidad is not null)
        {
            conjunto.Add(entidad);
        }
    }

    private sealed class InstanteUtcConversor()
        : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class InstanteUtcNulableConversor()
        : ValueConverter<DateTime?, DateTime?>(
            v => v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
}
