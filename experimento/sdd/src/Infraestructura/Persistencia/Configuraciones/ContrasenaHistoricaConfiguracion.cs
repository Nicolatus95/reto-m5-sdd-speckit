using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructura.Persistencia.Configuraciones;

public class ContrasenaHistoricaConfiguracion : IEntityTypeConfiguration<ContrasenaHistorica>
{
    public void Configure(EntityTypeBuilder<ContrasenaHistorica> builder)
    {
        builder.ToTable("ContrasenasHistoricas");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder.Property(h => h.HashContrasena).HasMaxLength(500).IsRequired();
        builder.HasIndex(h => new { h.UsuarioId, h.EstablecidaUtc });
    }
}
