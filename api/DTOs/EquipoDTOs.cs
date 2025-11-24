using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class EquipoDTO
    {
        public required int Id { get; set; }
        public required string NumeroSerie { get; set; }
        public required string Modelo { get; set; }
        public required string Marca { get; set; }
        public required string Tipo { get; set; }
        public required DateTime FechaAdquisicion { get; set; }
        public string? Descripcion { get; set; }
        public required string Estado { get; set; }
        public required List<ComponenteDTO> Componentes { get; set; }
        public required List<HistorialIncidenteDTO> HistorialIncidentes { get; set; }
    }

    public class EquipoCreacionDTO
    {
        [Required(ErrorMessage = "El número de serie es requerido")]
        [StringLength(50, ErrorMessage = "El número de serie no puede exceder 50 caracteres")]
        public string? NumeroSerie { get; set; }

        [Required(ErrorMessage = "El modelo es requerido")]
        [StringLength(100, ErrorMessage = "El modelo no puede exceder 100 caracteres")]
        public string? Modelo { get; set; }

        [Required(ErrorMessage = "La marca es requerida")]
        [StringLength(100, ErrorMessage = "La marca no puede exceder 100 caracteres")]
        public string? Marca { get; set; }

        [Required(ErrorMessage = "El tipo es requerido")]
        [StringLength(100, ErrorMessage = "El tipo no puede exceder 100 caracteres")]
        public string? Tipo { get; set; }

        [Required(ErrorMessage = "La fecha de adquisición es requerida")]
        [DataType(DataType.Date)]
        public DateTime FechaAdquisicion { get; set; } = DateTime.Today;

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "El estado es requerido")]
        public string Estado { get; set; } = "Disponible";

        [Required(ErrorMessage = "El equipo debe tener al menos un componente")]
        [MinLength(1, ErrorMessage = "El equipo debe tener al menos un componente")]
        public List<ComponenteCreacionDTO> Componentes { get; set; } = new List<ComponenteCreacionDTO>();
    }

    public class EquipoEdicionDTO
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El número de serie es requerido")]
        [StringLength(50, ErrorMessage = "El número de serie no puede exceder 50 caracteres")]
        public string? NumeroSerie { get; set; }

        [Required(ErrorMessage = "El modelo es requerido")]
        [StringLength(100, ErrorMessage = "El modelo no puede exceder 100 caracteres")]
        public string? Modelo { get; set; }

        [Required(ErrorMessage = "La marca es requerida")]
        [StringLength(100, ErrorMessage = "La marca no puede exceder 100 caracteres")]
        public string? Marca { get; set; }

        [Required(ErrorMessage = "El tipo es requerido")]
        [StringLength(100, ErrorMessage = "El tipo no puede exceder 100 caracteres")]
        public string? Tipo { get; set; }

        [Required(ErrorMessage = "La fecha de adquisición es requerida")]
        [DataType(DataType.Date)]
        public DateTime FechaAdquisicion { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "El estado es requerido")]
        public string Estado { get; set; } = "Disponible";

        [Required(ErrorMessage = "El equipo debe tener al menos un componente")]
        [MinLength(1, ErrorMessage = "El equipo debe tener al menos un componente")]
        public List<ComponenteCreacionDTO> Componentes { get; set; } = new List<ComponenteCreacionDTO>();
    }

    public class HistorialIncidenteDTO
    {
        public required int Id { get; set; }
        public required DateTime Fecha { get; set; }
        public required string Tipo { get; set; }
        public required string Descripcion { get; set; }
        public required string Prioridad { get; set; }
        public required string Estado { get; set; }
        public int? TicketId { get; set; }
        public required int EquipoId { get; set; }
        public required string EquipoNumeroSerie { get; set; }

        // NUEVAS PROPIEDADES PARA REVISIÓN
        public bool Revisado { get; set; }
        public DateTime? FechaRevision { get; set; }
        public string? RevisadoPor { get; set; }
        public string? ComentarioRevision { get; set; }
    }

    public class HistorialIncidenteCreacionDTO
    {
        [Required(ErrorMessage = "El tipo de incidente es requerido")]
        [StringLength(100, ErrorMessage = "El tipo no puede exceder 100 caracteres")]
        public required string Tipo { get; set; }

        [Required(ErrorMessage = "La descripción es requerida")]
        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres")]
        public required string Descripcion { get; set; }

        [StringLength(20, ErrorMessage = "La prioridad no puede exceder 20 caracteres")]
        public string Prioridad { get; set; } = "Media";

        [StringLength(50, ErrorMessage = "El estado no puede exceder 50 caracteres")]
        public string Estado { get; set; } = "Reportado";

        public int? TicketId { get; set; }
    }

    public class RevisarIncidenteDTO
    {
        [Required(ErrorMessage = "El comentario de revisión es requerido")]
        [StringLength(500, ErrorMessage = "El comentario no puede exceder 500 caracteres")]
        public required string Comentario { get; set; }
    }

    public class ComponenteDTO
    {
        public required int Id { get; set; }
        public required string Nombre { get; set; }
        public string? NumeroSerie { get; set; }
        public string? Modelo { get; set; }
        public string? Marca { get; set; }
        public string? Especificaciones { get; set; }
        public required string Estado { get; set; }
        public required int EquipoId { get; set; }
        public required string EquipoNumeroSerie { get; set; }
    }

    public class ComponenteCreacionDTO
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "El nombre del componente es requerido")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres")]
        public string? Nombre { get; set; }

        [StringLength(50, ErrorMessage = "El número de serie no puede exceder 50 caracteres")]
        public string? NumeroSerie { get; set; }

        [StringLength(100, ErrorMessage = "El modelo no puede exceder 100 caracteres")]
        public string? Modelo { get; set; }

        [StringLength(100, ErrorMessage = "La marca no puede exceder 100 caracteres")]
        public string? Marca { get; set; }

        public string? Especificaciones { get; set; }

        [Required(ErrorMessage = "El estado del componente es requerido")]
        public string Estado { get; set; } = "Operativo";
    }

    public class CambiarEstadoDTO
    {
        [Required(ErrorMessage = "El estado es requerido")]
        public required string Estado { get; set; }
    }

    public class EquipoReporteDTO
    {
        public required int TotalEquipos { get; set; }
        public required int EquiposDisponibles { get; set; }
        public required int EquiposEnUso { get; set; }
        public required int EquiposEnMantenimiento { get; set; }
        public required int EquiposDadosDeBaja { get; set; }
        public required List<EquipoDTO> UltimosEquiposRegistrados { get; set; }
        public required List<HistorialIncidenteDTO> UltimosIncidentes { get; set; }
    }
}