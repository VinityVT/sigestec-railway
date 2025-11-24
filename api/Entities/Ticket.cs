using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class Ticket
    {
        public int Id { get; set; }

        [Required]
        public string UsuarioId { get; set; } = null!;
        public Usuario? Usuario { get; set; }

        public string? TecnicoId { get; set; }
        public Usuario? TecnicoAsignado { get; set; }

        [Required]
        [MaxLength(100)]
        public string Titulo { get; set; } = null!;

        [Required]
        public string Descripcion { get; set; } = null!;

        [Required]
        public string TipoProblema { get; set; } = null!;

        [Required]
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime? FechaResolucion { get; set; }

        [Required]
        public string Estado { get; set; } = "En espera";

        [Required]
        public string Prioridad { get; set; } = "Media";

        public ICollection<HistorialTicket> Historial { get; set; } = new List<HistorialTicket>();
    }
}