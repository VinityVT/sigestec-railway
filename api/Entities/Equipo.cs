using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGESTEC.API.Entities
{
    public class Equipo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string NumeroSerie { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Modelo { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Marca { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Tipo { get; set; } = null!;

        [Required]
        public DateTime FechaAdquisicion { get; set; }

        [MaxLength(500)]
        public string? Descripcion { get; set; }

        [Required]
        [MaxLength(50)]
        public string Estado { get; set; } = "Disponible"; // Disponible, EnUso, EnMantenimiento, DadoDeBaja

        public ICollection<Componente> Componentes { get; set; } = new List<Componente>();
        public ICollection<HistorialIncidente> HistorialIncidentes { get; set; } = new List<HistorialIncidente>();
    }
}