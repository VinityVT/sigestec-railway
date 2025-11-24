using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class ResolverTicketDTO
    {
        [Required(ErrorMessage = "El comentario de resolución es requerido")]
        [StringLength(500, ErrorMessage = "El comentario no puede exceder 500 caracteres")]
        public required string Comentario { get; set; }
    }
}