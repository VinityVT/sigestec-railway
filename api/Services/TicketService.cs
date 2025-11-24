using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using SIGESTEC.API.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public class TicketService : ITicketService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<Usuario> _userManager;
        private readonly IPhotoService _photoService;
        private readonly ILogger<TicketService> _logger;

        public TicketService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<Usuario> userManager,
            IPhotoService photoService,
            ILogger<TicketService> logger)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _photoService = photoService;
            _logger = logger;
        }

        public async Task<List<TicketDTO>> ObtenerTodos()
        {
            var tickets = await _context.Tickets
                .Include(t => t.Usuario)
                .Include(t => t.TecnicoAsignado)
                .Include(t => t.Historial)
                .OrderByDescending(t => t.FechaCreacion)
                .ToListAsync();

            var ticketDTOs = new List<TicketDTO>();

            foreach (var ticket in tickets)
            {
                var dto = await MapToDetailedDTO(ticket);
                ticketDTOs.Add(dto);
            }

            return ticketDTOs;
        }

        public async Task<List<TicketDTO>> ObtenerPorUsuario(string usuarioId)
        {
            var tickets = await _context.Tickets
                .Where(t => t.UsuarioId == usuarioId)
                .Include(t => t.Usuario)
                .Include(t => t.TecnicoAsignado)
                .Include(t => t.Historial)
                .OrderByDescending(t => t.FechaCreacion)
                .ToListAsync();

            var ticketDTOs = new List<TicketDTO>();

            foreach (var ticket in tickets)
            {
                var dto = await MapToDetailedDTO(ticket);
                ticketDTOs.Add(dto);
            }

            return ticketDTOs;
        }

        public async Task<TicketDTO?> ObtenerPorId(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Usuario)
                .Include(t => t.TecnicoAsignado)
                .Include(t => t.Historial)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null) return null;

            return await MapToDetailedDTO(ticket);
        }

        private async Task<TicketDTO> MapToDetailedDTO(Ticket ticket)
        {
            var dto = new TicketDTO
            {
                Id = ticket.Id,
                Titulo = ticket.Titulo,
                Descripcion = ticket.Descripcion,
                TipoProblema = ticket.TipoProblema,

                // Información del usuario
                UsuarioId = ticket.UsuarioId,
                UsuarioNombre = ticket.Usuario?.NombreCompleto ?? "Usuario no encontrado",
                UsuarioEmail = ticket.Usuario?.Email ?? "N/A",
                UsuarioDepartamento = "Sistemas",
                UsuarioTelefono = ticket.Usuario?.PhoneNumber ?? "N/A",

                // Información del técnico
                TecnicoId = ticket.TecnicoId,
                TecnicoNombre = ticket.TecnicoAsignado?.NombreCompleto ?? "No asignado",
                TecnicoEmail = ticket.TecnicoAsignado?.Email ?? "N/A",
                TecnicoEspecialidad = ticket.TecnicoAsignado?.Especialidad ?? "N/A",

                // Fechas y estado
                FechaCreacion = ticket.FechaCreacion,
                FechaAsignacion = ticket.TecnicoId != null ? ticket.FechaCreacion : (DateTime?)null,
                FechaResolucion = ticket.FechaResolucion,
                Estado = ticket.Estado,
                Prioridad = ticket.Prioridad,
                ComentarioResolucion = ticket.Historial
                    .FirstOrDefault(h => h.Accion.Contains("resuelto"))?.Comentario
            };

            // Obtener fotos de perfil
            await ObtenerFotosPerfil(dto);

            // Calcular tiempo de resolución si está resuelto
            if (ticket.FechaResolucion.HasValue && ticket.Estado == "Terminado")
            {
                dto.TiempoResolucion = ticket.FechaResolucion.Value - ticket.FechaCreacion;
            }

            // Obtener información de cancelación - MODIFICADO: Buscar nombre del usuario que canceló
            var cancelacion = ticket.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado"));
            if (cancelacion != null)
            {
                dto.ComentarioCancelacion = cancelacion.Comentario;

                // ✅ NUEVO: Obtener el nombre del usuario que canceló
                var usuarioCancelador = await _userManager.FindByIdAsync(cancelacion.UsuarioId);
                if (usuarioCancelador != null)
                {
                    dto.CanceladoPor = usuarioCancelador.NombreCompleto;
                }
                else
                {
                    // Si no se encuentra el usuario, usar el ID como fallback
                    dto.CanceladoPor = $"Usuario ({cancelacion.UsuarioId})";
                }
            }

            return dto;
        }

        private async Task ObtenerFotosPerfil(TicketDTO dto)
        {
            try
            {
                _logger.LogInformation("Obteniendo fotos de perfil para el ticket {TicketId}", dto.Id);

                // Obtener foto del usuario solicitante
                if (!string.IsNullOrEmpty(dto.UsuarioId))
                {
                    var usuarioFotoUrl = await _photoService.GetUserPhotoUrlAsync(dto.UsuarioId);
                    if (!string.IsNullOrEmpty(usuarioFotoUrl))
                    {
                        dto.UsuarioFotoPerfil = usuarioFotoUrl;
                        _logger.LogInformation("Foto de usuario encontrada: {FotoUrl}", dto.UsuarioFotoPerfil);
                    }
                    else
                    {
                        dto.UsuarioFotoPerfil = null;
                        _logger.LogInformation("No se encontró foto para el usuario {UsuarioId}", dto.UsuarioId);
                    }
                }

                // Obtener foto del técnico asignado
                if (!string.IsNullOrEmpty(dto.TecnicoId))
                {
                    var tecnicoFotoUrl = await _photoService.GetUserPhotoUrlAsync(dto.TecnicoId);
                    if (!string.IsNullOrEmpty(tecnicoFotoUrl))
                    {
                        dto.TecnicoFotoPerfil = tecnicoFotoUrl;
                        _logger.LogInformation("Foto de técnico encontrada: {FotoUrl}", dto.TecnicoFotoPerfil);
                    }
                    else
                    {
                        dto.TecnicoFotoPerfil = null;
                        _logger.LogInformation("No se encontró foto para el técnico {TecnicoId}", dto.TecnicoId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener fotos de perfil para el ticket {TicketId}", dto.Id);
                // No lanzar excepción para no romper el flujo principal
            }
        }

        public async Task<TicketDTO> CrearTicket(TicketCreacionDTO modelo, string usuarioId)
        {
            var usuario = await _userManager.FindByIdAsync(usuarioId);
            if (usuario == null)
                throw new KeyNotFoundException("Usuario no encontrado");

            var ticket = new Ticket
            {
                UsuarioId = usuarioId,
                Titulo = modelo.Titulo,
                Descripcion = modelo.Descripcion,
                TipoProblema = modelo.TipoProblema,
                Prioridad = modelo.Prioridad,
                Estado = "En espera",
                FechaCreacion = DateTime.UtcNow
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            return await MapToDetailedDTO(ticket);
        }

        public async Task ActualizarTicket(int id, TicketActualizacionDTO modelo, string usuarioId)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null)
                throw new KeyNotFoundException("Ticket no encontrado");

            var estadoAnterior = ticket.Estado;

            if (!string.IsNullOrEmpty(modelo.Estado))
            {
                ticket.Estado = modelo.Estado;
                if (modelo.Estado == "Terminado")
                    ticket.FechaResolucion = DateTime.UtcNow;
            }

            if (!string.IsNullOrEmpty(modelo.TecnicoId))
                ticket.TecnicoId = modelo.TecnicoId;

            var accion = !string.IsNullOrEmpty(modelo.Estado)
                ? $"Estado cambiado a {modelo.Estado}"
                : "Ticket actualizado";

            var historial = new HistorialTicket
            {
                TicketId = ticket.Id,
                UsuarioId = usuarioId,
                Accion = accion,
                Comentario = modelo.Comentario ?? string.Empty,
                Fecha = DateTime.UtcNow
            };

            _context.HistorialTickets.Add(historial);
            await _context.SaveChangesAsync();
        }

        public async Task CancelarTicket(int id, string usuarioId, string comentario)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Usuario)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
                throw new KeyNotFoundException("Ticket no encontrado");

            // Verificar que el usuario que cancela es el dueño del ticket o un admin/tecnico
            var usuario = await _userManager.FindByIdAsync(usuarioId);
            var isAdmin = await _userManager.IsInRoleAsync(usuario, "Admin");
            var isTecnico = await _userManager.IsInRoleAsync(usuario, "Tecnico");

            if (ticket.UsuarioId != usuarioId && !isAdmin && !isTecnico)
            {
                throw new UnauthorizedAccessException("No tienes permisos para cancelar este ticket");
            }

            // Verificar que el ticket se puede cancelar (no está ya terminado o cancelado)
            if (ticket.Estado == "Terminado" || ticket.Estado == "Cancelado")
            {
                throw new InvalidOperationException($"No se puede cancelar un ticket que ya está {ticket.Estado.ToLower()}");
            }

            var estadoAnterior = ticket.Estado;
            ticket.Estado = "Cancelado";
            ticket.FechaResolucion = DateTime.UtcNow;

            var historial = new HistorialTicket
            {
                TicketId = ticket.Id,
                UsuarioId = usuarioId,
                Accion = "Ticket cancelado",
                Comentario = comentario ?? "Cancelado por el usuario",
                Fecha = DateTime.UtcNow
            };

            _context.HistorialTickets.Add(historial);
            await _context.SaveChangesAsync();
        }

        public async Task<EstadisticasTicketsDTO> ObtenerEstadisticasAsync(string periodo)
        {
            var fechaInicio = periodo switch
            {
                "dia" => DateTime.UtcNow.AddDays(-1),
                "semana" => DateTime.UtcNow.AddDays(-7),
                "mes" => DateTime.UtcNow.AddMonths(-1),
                "año" => DateTime.UtcNow.AddYears(-1),
                _ => DateTime.UtcNow.AddDays(-7)
            };

            var tickets = await _context.Tickets
                .Where(t => t.FechaCreacion >= fechaInicio)
                .ToListAsync();

            var ticketsResueltos = tickets
                .Where(t => t.Estado == "Terminado" && t.FechaResolucion.HasValue)
                .ToList();

            double? tiempoPromedio = ticketsResueltos.Any()
                ? ticketsResueltos.Average(t => (t.FechaResolucion!.Value - t.FechaCreacion).TotalHours)
                : null;

            return new EstadisticasTicketsDTO
            {
                TotalTickets = tickets.Count,
                TicketsResueltos = ticketsResueltos.Count,
                PorEstado = tickets.GroupBy(t => t.Estado)
                                  .ToDictionary(g => g.Key, g => g.Count()),
                TiempoPromedioResolucionHoras = tiempoPromedio,
                ProblemasFrecuentes = tickets.GroupBy(t => t.TipoProblema)
                                            .OrderByDescending(g => g.Count())
                                            .Take(5)
                                            .ToDictionary(g => g.Key, g => g.Count())
            };
        }

        public async Task AsignarTicketATecnico(int ticketId, string tecnicoId, string usuarioId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null)
                throw new KeyNotFoundException("Ticket no encontrado");

            // Verificar que el técnico existe y es técnico
            var tecnico = await _userManager.FindByIdAsync(tecnicoId);
            if (tecnico == null || !tecnico.EsTecnico)
                throw new InvalidOperationException("El técnico especificado no existe o no tiene permisos de técnico");

            // Verificar que el ticket no esté ya asignado o resuelto
            if (ticket.Estado == "Terminado" || ticket.Estado == "Cancelado")
                throw new InvalidOperationException($"No se puede asignar un ticket que está {ticket.Estado.ToLower()}");

            var estadoAnterior = ticket.Estado;
            ticket.TecnicoId = tecnicoId;
            ticket.Estado = "En progreso";

            var historial = new HistorialTicket
            {
                TicketId = ticket.Id,
                UsuarioId = usuarioId,
                Accion = $"Ticket asignado a {tecnico.NombreCompleto}",
                Comentario = $"Asignado por {usuarioId}",
                Fecha = DateTime.UtcNow
            };

            _context.HistorialTickets.Add(historial);
            await _context.SaveChangesAsync();
        }
        public async Task MarcarComoResueltoAsync(int ticketId, string comentario, string usuarioId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null)
                throw new KeyNotFoundException("Ticket no encontrado");

            if (ticket.Estado == "Terminado")
                throw new InvalidOperationException("El ticket ya está resuelto");

            var estadoAnterior = ticket.Estado;
            ticket.Estado = "Terminado";
            ticket.FechaResolucion = DateTime.UtcNow;

            var historial = new HistorialTicket
            {
                TicketId = ticketId,
                UsuarioId = usuarioId,
                Accion = "Ticket marcado como resuelto",
                Comentario = comentario,
                Fecha = DateTime.UtcNow
            };

            _context.HistorialTickets.Add(historial);
            await _context.SaveChangesAsync();
        }
    }
}