using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class TicketCreacionDTO
    {
        [Required]
        public required string Titulo { get; set; }

        [Required]
        public required string Descripcion { get; set; }

        [Required]
        public required string TipoProblema { get; set; }

        [Required]
        public string Prioridad { get; set; } = "Media";
    }

    public class TicketDTO
    {
        public required int Id { get; set; }
        public required string Titulo { get; set; }
        public required string Descripcion { get; set; }
        public required string TipoProblema { get; set; }
        public required string UsuarioId { get; set; }
        public required string UsuarioNombre { get; set; }
        public required string UsuarioEmail { get; set; }
        public string? UsuarioDepartamento { get; set; }
        public string? UsuarioTelefono { get; set; }
        public string? UsuarioFotoPerfil { get; set; } // ✅ AGREGADO
        public string? TecnicoId { get; set; }
        public string? TecnicoNombre { get; set; }
        public string? TecnicoEmail { get; set; }
        public string? TecnicoEspecialidad { get; set; }
        public string? TecnicoFotoPerfil { get; set; } // ✅ AGREGADO
        public required DateTime FechaCreacion { get; set; }
        public DateTime? FechaAsignacion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public required string Estado { get; set; }
        public required string Prioridad { get; set; }
        public string? ComentarioResolucion { get; set; }
        public string? ComentarioCancelacion { get; set; }
        public string? CanceladoPor { get; set; }
        public TimeSpan? TiempoResolucion { get; set; }
    }

    public class TicketActualizacionDTO
    {
        public string? Estado { get; set; }
        public string? TecnicoId { get; set; }
        public string? Comentario { get; set; }
    }

    public class CancelarTicketDTO
    {
        [Required(ErrorMessage = "El comentario de cancelación es requerido")]
        [StringLength(500, ErrorMessage = "El comentario no puede exceder 500 caracteres")]
        public required string Comentario { get; set; }
    }

    // DTO para el historial del ticket
    public class HistorialTicketDTO
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Accion { get; set; } = null!;
        public string? Comentario { get; set; }
        public string UsuarioId { get; set; } = null!;
        public string UsuarioNombre { get; set; } = null!;
    }

    // DTO para el historial del usuario
    public class HistorialUsuarioDTO
    {
        public int TicketId { get; set; }
        public string Titulo { get; set; } = null!;
        public string TipoProblema { get; set; } = null!;
        public string Estado { get; set; } = null!;
        public string Prioridad { get; set; } = null!;
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public string TecnicoAsignado { get; set; } = null!;
        public TimeSpan? TiempoResolucion { get; set; }
        public string? ComentarioResolucion { get; set; }
        public string? ComentarioCancelacion { get; set; }
    }

    public class AsignarTicketDTO
    {
        [Required(ErrorMessage = "El ID del técnico es requerido")]
        public required string TecnicoId { get; set; }
    }
}