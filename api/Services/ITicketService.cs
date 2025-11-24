using SIGESTEC.API.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public interface ITicketService
    {
        Task<List<TicketDTO>> ObtenerTodos();
        Task<List<TicketDTO>> ObtenerPorUsuario(string usuarioId);
        Task<TicketDTO?> ObtenerPorId(int id);
        Task<TicketDTO> CrearTicket(TicketCreacionDTO modelo, string usuarioId);
        Task ActualizarTicket(int id, TicketActualizacionDTO modelo, string usuarioId);
        Task CancelarTicket(int id, string usuarioId, string comentario);
        Task<EstadisticasTicketsDTO> ObtenerEstadisticasAsync(string periodo);  
        Task MarcarComoResueltoAsync(int ticketId, string comentario, string usuarioId);
        Task AsignarTicketATecnico(int ticketId, string tecnicoId, string usuarioId);
    }
}