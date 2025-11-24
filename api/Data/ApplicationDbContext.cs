using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Entities;
using System.Reflection.Emit;

namespace SIGESTEC.API.Data
{
    public class ApplicationDbContext : IdentityDbContext<Usuario>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Ticket> Tickets { get; set; } = null!;
        public DbSet<HistorialTicket> HistorialTickets { get; set; } = null!;
        public DbSet<Equipo> Equipos { get; set; } = null!;
        public DbSet<Componente> Componentes { get; set; } = null!;
        public DbSet<Empleado> Empleados { get; set; } = null!;
        public DbSet<HistorialIncidente> HistorialIncidentes { get; set; } = null!;
        public DbSet<ConfiguracionSistema> ConfiguracionesSistema { get; set; }
        public DbSet<Inventario> Inventarios { get; set; } = null!;
        public DbSet<ManualUsuario> ManualesUsuario { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Ticket>()
                .HasOne(t => t.Usuario)
                .WithMany(u => u.Tickets!)
                .HasForeignKey(t => t.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Ticket>()
                .HasOne(t => t.TecnicoAsignado)
                .WithMany()
                .HasForeignKey(t => t.TecnicoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<HistorialTicket>()
                .HasOne(h => h.Ticket)
                .WithMany(t => t.Historial!)
                .HasForeignKey(h => h.TicketId);

            builder.Entity<Equipo>(entity =>
            {
                entity.HasIndex(e => e.NumeroSerie).IsUnique();
                entity.Property(e => e.Estado).HasDefaultValue("Disponible");

                entity.HasMany(e => e.Componentes!)
                    .WithOne(c => c.Equipo!)
                    .HasForeignKey(c => c.EquipoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.HistorialIncidentes!)
                    .WithOne(h => h.Equipo!)
                    .HasForeignKey(h => h.EquipoId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Componente>(entity =>
            {
                entity.Property(c => c.Estado).HasDefaultValue("Operativo");
            });

            builder.Entity<HistorialIncidente>(entity =>
            {
                entity.Property(h => h.Fecha).HasDefaultValueSql("GETDATE()");
                entity.Property(h => h.Estado).HasDefaultValue("Reportado");
                entity.Property(h => h.Prioridad).HasDefaultValue("Media");
            });

            builder.Entity<Empleado>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NombreCompleto).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Departamento).HasMaxLength(100);
                entity.Property(e => e.Posicion).HasMaxLength(100);
                entity.Property(e => e.FechaContratacion).IsRequired();
            });

            builder.Entity<Inventario>(entity =>
            {
                entity.Property(e => e.FechaRegistro).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.FechaActualizacion).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.StockActual).HasDefaultValue(0);
            });

            builder.Entity<ManualUsuario>(entity =>
            {
                entity.HasKey(m => m.Id);
                entity.Property(m => m.NombreArchivo).IsRequired().HasMaxLength(200);
                entity.Property(m => m.TipoContenido).IsRequired().HasMaxLength(50);
                entity.Property(m => m.Version).HasMaxLength(10);
                entity.Property(m => m.UsuarioSubioNombre).HasMaxLength(100);
                entity.Property(m => m.Tamaño).IsRequired();
                entity.Property(m => m.FechaSubida).IsRequired();
                entity.Property(m => m.Activo).IsRequired();
                entity.Property(m => m.Contenido)
                      .IsRequired()
                      .HasColumnType("varbinary(max)");
            });
        }
    }
}