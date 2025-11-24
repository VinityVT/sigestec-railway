using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.Entities
{
    public class Componente
    {
        public int Id { get; set; }

        [Required]
        public int EquipoId { get; set; }
        public Equipo? Equipo { get; set; }

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = null!;

        [MaxLength(50)]
        public string? NumeroSerie { get; set; }

        [MaxLength(100)]
        public string? Modelo { get; set; }

        [MaxLength(100)]
        public string? Marca { get; set; }

        public string? Especificaciones { get; set; }

        [Required]
        [MaxLength(50)]
        public string Estado { get; set; } = "Operativo";
    }
}