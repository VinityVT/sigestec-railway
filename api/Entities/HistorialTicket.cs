using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class HistorialTicket
    {
        public int Id { get; set; }

        [Required]
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        [Required]
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        [Required]
        public string Accion { get; set; } = null!;

        public string? Comentario { get; set; }

        [Required]
        public string UsuarioId { get; set; } = null!;
    }
}