using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class ConfiguracionSistema
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Clave { get; set; }

        [Required]
        public string Valor { get; set; }

        public string Descripcion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
    }
}