using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class HistorialIncidente
    {
        public int Id { get; set; }

        [Required]
        public int EquipoId { get; set; }
        public Equipo? Equipo { get; set; }

        [Required]
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(100)]
        public string Tipo { get; set; } = null!; // Hardware, Software, Red, Otro

        [Required]
        [MaxLength(500)]
        public string Descripcion { get; set; } = null!;

        [MaxLength(20)]
        public string? Prioridad { get; set; } // Baja, Media, Alta, Crítica

        [MaxLength(50)]
        public string? Estado { get; set; } // Reportado, EnProceso, Resuelto, Cerrado

        public int? TicketId { get; set; }

        // NUEVAS PROPIEDADES PARA REVISIÓN
        public bool Revisado { get; set; } = false;
        public DateTime? FechaRevision { get; set; }

        [MaxLength(100)]
        public string? RevisadoPor { get; set; }

        [MaxLength(500)]
        public string? ComentarioRevision { get; set; }
    }
}