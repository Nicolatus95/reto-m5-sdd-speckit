using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructura.Persistencia.Configuraciones;

public class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.NombreUsuario).HasMaxLength(50).IsRequired();
        builder.Property(u => u.NombreUsuarioNormalizado).HasMaxLength(50).IsRequired();
        builder.HasIndex(u => u.NombreUsuarioNormalizado).IsUnique();
        builder.Property(u => u.NombreCompleto).HasMaxLength(Usuario.LongitudMaximaNombreCompleto).IsRequired();
        builder.Property(u => u.HashContrasena).HasMaxLength(500).IsRequired();
        builder.Property(u => u.ContrasenaCambiadaUtc).IsRequired();
        builder.Property(u => u.Version).IsConcurrencyToken();

        builder.HasMany(u => u.HistorialContrasenas)
            .WithOne()
            .HasForeignKey(h => h.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.Roles)
            .WithMany()
            .UsingEntity(
                "UsuarioRol",
                derecha => derecha.HasOne(typeof(Rol)).WithMany().HasForeignKey("RolId").OnDelete(DeleteBehavior.Cascade),
                izquierda => izquierda.HasOne(typeof(Usuario)).WithMany().HasForeignKey("UsuarioId").OnDelete(DeleteBehavior.Cascade),
                union => union.HasKey("UsuarioId", "RolId"));
    }
}
