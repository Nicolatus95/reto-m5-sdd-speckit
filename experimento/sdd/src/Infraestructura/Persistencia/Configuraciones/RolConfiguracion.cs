using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructura.Persistencia.Configuraciones;

public class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Nombre).HasMaxLength(Rol.LongitudMaximaNombre).IsRequired();
        builder.Property(r => r.NombreNormalizado).HasMaxLength(Rol.LongitudMaximaNombre).IsRequired();
        builder.HasIndex(r => r.NombreNormalizado).IsUnique();
        builder.Property(r => r.Version).IsConcurrencyToken();
        builder.Ignore(r => r.Opciones);
        builder.HasMany(r => r.OpcionesAsignadas)
            .WithOne()
            .HasForeignKey(o => o.RolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolOpcionConfiguracion : IEntityTypeConfiguration<RolOpcion>
{
    public void Configure(EntityTypeBuilder<RolOpcion> builder)
    {
        builder.ToTable("RolOpcion");
        builder.HasKey(o => new { o.RolId, o.OpcionCodigo });
        builder.Property(o => o.OpcionCodigo).HasMaxLength(50);
        builder.HasOne<OpcionMenu>()
            .WithMany()
            .HasForeignKey(o => o.OpcionCodigo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
