using Dominio.Constantes;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructura.Persistencia.Configuraciones;

public class OpcionMenuConfiguracion : IEntityTypeConfiguration<OpcionMenu>
{
    public void Configure(EntityTypeBuilder<OpcionMenu> builder)
    {
        builder.ToTable("OpcionesMenu");
        builder.HasKey(o => o.Codigo);
        builder.Property(o => o.Codigo).HasMaxLength(50);
        builder.Property(o => o.Nombre).HasMaxLength(100).IsRequired();
        builder.HasData(
            OpcionesMenu.Todas.Select(codigo => new OpcionMenu { Codigo = codigo, Nombre = OpcionesMenu.Nombres[codigo] }));
    }
}
