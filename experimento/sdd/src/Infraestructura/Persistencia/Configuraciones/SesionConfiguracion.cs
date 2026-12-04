using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructura.Persistencia.Configuraciones;

public class SesionConfiguracion : IEntityTypeConfiguration<Sesion>
{
    public void Configure(EntityTypeBuilder<Sesion> builder)
    {
        builder.ToTable("Sesiones");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.HashToken).HasMaxLength(100).IsRequired();
        builder.HasIndex(s => s.HashToken).IsUnique();
        builder.HasIndex(s => s.UsuarioId);
        builder.Property(s => s.MotivoCierre).HasConversion<string>().HasMaxLength(50);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(s => s.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class EventoSeguridadConfiguracion : IEntityTypeConfiguration<EventoSeguridad>
{
    public void Configure(EntityTypeBuilder<EventoSeguridad> builder)
    {
        builder.ToTable("EventosSeguridad");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.FechaUtc);
        builder.Property(e => e.ActorNombreUsuario).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Accion).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.Resultado).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.Detalle).HasMaxLength(EventoSeguridad.LongitudMaximaDetalle);
    }
}

public class ControlAdministracionConfiguracion : IEntityTypeConfiguration<ControlAdministracion>
{
    public void Configure(EntityTypeBuilder<ControlAdministracion> builder)
    {
        builder.ToTable("ControlAdministracion");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Version).IsConcurrencyToken();
        builder.HasData(new { Id = 1, Version = 0 });
    }
}
