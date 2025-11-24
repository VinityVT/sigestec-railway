using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class Empleado
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string NombreCompleto { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = null!;

        [MaxLength(20)]
        public string? Telefono { get; set; }

        [MaxLength(100)]
        public string? Departamento { get; set; }

        [MaxLength(100)]
        public string? Posicion { get; set; }

        [Required]
        public DateTime FechaContratacion { get; set; } = DateTime.UtcNow;
    }
}