using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Infraestructura.Persistencia;

public sealed class ContextoSeguridad(DbContextOptions<ContextoSeguridad> opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<EventoAuditoria> Auditoria => Set<EventoAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("Usuarios");
            usuario.HasKey(u => u.Id);
            usuario.Property(u => u.NombreUsuario).HasMaxLength(ReglasDeNombreUsuarioLongitud).IsRequired();
            usuario.HasIndex(u => u.NombreUsuario).IsUnique();
            usuario.Property(u => u.NombreCompleto).HasMaxLength(Usuario.LongitudMaximaNombreCompleto).IsRequired();
            usuario.Property(u => u.HashContrasena).HasMaxLength(300).IsRequired();
            usuario.HasMany(u => u.Roles)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UsuariosRoles",
                    derecha => derecha.HasOne<Rol>().WithMany().HasForeignKey("RolId").OnDelete(DeleteBehavior.Restrict),
                    izquierda => izquierda.HasOne<Usuario>().WithMany().HasForeignKey("UsuarioId").OnDelete(DeleteBehavior.Cascade));
            usuario.Navigation(u => u.Roles).HasField("_roles");
            usuario.HasMany(u => u.Historial)
                .WithOne()
                .HasForeignKey("UsuarioId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            usuario.Navigation(u => u.Historial).HasField("_historial");
        });

        modelo.Entity<ContrasenaAnterior>(anterior =>
        {
            anterior.ToTable("ContrasenasAnteriores");
            anterior.HasKey(a => a.Id);
            anterior.Property(a => a.Id).ValueGeneratedNever();
            anterior.Property(a => a.Hash).HasMaxLength(300).IsRequired();
        });

        modelo.Entity<Rol>(rol =>
        {
            rol.ToTable("Roles");
            rol.HasKey(r => r.Id);
            rol.Property(r => r.Nombre).HasMaxLength(Rol.LongitudMaximaNombre).IsRequired();
            rol.HasIndex(r => r.Nombre).IsUnique();
            rol.Property(r => r.Descripcion).HasMaxLength(Rol.LongitudMaximaDescripcion);
            rol.Ignore(r => r.Opciones);
            rol.Property<HashSet<OpcionMenu>>("_opciones")
                .HasColumnName("Opciones")
                .HasMaxLength(500)
                .HasConversion(
                    opciones => string.Join(',', opciones.Order()),
                    texto => ConvertirOpciones(texto),
                    new ValueComparer<HashSet<OpcionMenu>>(
                        (a, b) => a!.SetEquals(b!),
                        opciones => opciones.Aggregate(0, (hash, opcion) => hash ^ opcion.GetHashCode()),
                        opciones => new HashSet<OpcionMenu>(opciones)));
        });

        modelo.Entity<Sesion>(sesion =>
        {
            sesion.ToTable("Sesiones");
            sesion.HasKey(s => s.Id);
            sesion.HasIndex(s => s.UsuarioId);
            sesion.HasOne<Usuario>().WithMany().HasForeignKey(s => s.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<EventoAuditoria>(evento =>
        {
            evento.ToTable("Auditoria");
            evento.HasKey(e => e.Id);
            evento.HasIndex(e => e.Fecha);
            evento.Property(e => e.Tipo).HasConversion<string>().HasMaxLength(50);
            evento.Property(e => e.NombreUsuarioActor).HasMaxLength(100);
            evento.Property(e => e.Detalle).HasMaxLength(EventoAuditoria.LongitudMaximaDetalle);
            evento.Property(e => e.DireccionIp).HasMaxLength(45);
        });
    }

    private const int ReglasDeNombreUsuarioLongitud = Dominio.Reglas.ReglasDeNombreUsuario.LongitudMaxima;

    private static HashSet<OpcionMenu> ConvertirOpciones(string texto) =>
        texto.Length == 0
            ? []
            : [.. texto.Split(',').Select(Enum.Parse<OpcionMenu>)];
}
