using SIGESTEC.API.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public interface IEquipoService
    {
        Task<List<EquipoDTO>> ObtenerTodos();
        Task<List<EquipoDTO>> ObtenerEquiposDisponibles();
        Task<List<EquipoDTO>> ObtenerEquiposPorEstado(string estado);
        Task<EquipoDTO?> ObtenerPorId(int id);
        Task<EquipoDTO> CrearEquipo(EquipoCreacionDTO modelo);
        Task<bool> ActualizarEquipo(int id, EquipoCreacionDTO modelo);
        Task<bool> CambiarEstadoEquipo(int id, string estado);
        Task<bool> EliminarEquipo(int id);
        Task<List<HistorialIncidenteDTO>> ObtenerHistorialPorEquipo(int equipoId);
        Task<List<HistorialIncidenteDTO>> ObtenerHistorialPorEstado(string estado);
        Task<HistorialIncidenteDTO?> AgregarIncidente(int equipoId, HistorialIncidenteCreacionDTO incidente);
        Task<bool> ActualizarIncidente(int incidenteId, HistorialIncidenteCreacionDTO incidente);
        Task<ComponenteDTO?> ObtenerComponentePorId(int componenteId);
        Task<bool> ActualizarComponente(int componenteId, ComponenteCreacionDTO modelo);
        Task<bool> CambiarEstadoComponente(int componenteId, string estado);
        Task<EquipoReporteDTO> GenerarReporteInventario();
        Task<bool> RevisarIncidente(int incidenteId, string comentario, string revisadoPor);
        Task<int> ObtenerCountIncidentesNoRevisados(int equipoId);
        Task<HistorialIncidenteDTO> ObtenerIncidentePorId(int incidenteId);
    }
}