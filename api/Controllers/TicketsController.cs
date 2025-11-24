using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Services;
using SigestecApi.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SIGESTEC.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/Tickets")]
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TicketsController> _logger;

        public TicketsController(ITicketService ticketService, ApplicationDbContext context, ILogger<TicketsController> logger)
        {
            _ticketService = ticketService;
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<TicketDTO>>> ObtenerTodos()
        {
            var tickets = await _ticketService.ObtenerTodos();
            return Ok(tickets);
        }

        [HttpGet("mis-tickets")]
        public async Task<ActionResult<List<TicketDTO>>> ObtenerMisTickets()
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            var tickets = await _ticketService.ObtenerPorUsuario(usuarioId);
            return Ok(tickets);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TicketDTO>> ObtenerPorId(int id)
        {
            var ticket = await _ticketService.ObtenerPorId(id);
            if (ticket == null)
                return NotFound();

            return Ok(ticket);
        }

        [HttpGet("{id}/historial")]
        public async Task<ActionResult<List<HistorialTicketDTO>>> ObtenerHistorial(int id)
        {
            try
            {
                var historial = await _context.HistorialTickets
                    .Where(h => h.TicketId == id)
                    .OrderByDescending(h => h.Fecha)
                    .Select(h => new HistorialTicketDTO
                    {
                        Id = h.Id,
                        Fecha = h.Fecha,
                        Accion = h.Accion,
                        Comentario = h.Comentario,
                        UsuarioId = h.UsuarioId,
                        UsuarioNombre = _context.Users
                            .Where(u => u.Id == h.UsuarioId)
                            .Select(u => u.NombreCompleto)
                            .FirstOrDefault() ?? "Usuario no encontrado"
                    })
                    .ToListAsync();

                return Ok(historial);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener historial del ticket {TicketId}", id);
                return StatusCode(500, "Error interno del servidor");
            }
        }

        [HttpGet("{id}/historial-usuario")]
        public async Task<ActionResult<List<HistorialUsuarioDTO>>> ObtenerHistorialUsuario(int id)
        {
            try
            {
                // Obtener el ticket actual para identificar al usuario solicitante
                var ticketActual = await _context.Tickets
                    .Include(t => t.Usuario)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (ticketActual == null)
                {
                    return NotFound("Ticket no encontrado");
                }

                var usuarioId = ticketActual.UsuarioId;

                // Obtener todos los tickets del usuario solicitante
                var ticketsUsuario = await _context.Tickets
                    .Where(t => t.UsuarioId == usuarioId)
                    .Include(t => t.Usuario)
                    .Include(t => t.TecnicoAsignado)
                    .Include(t => t.Historial)
                    .OrderByDescending(t => t.FechaCreacion)
                    .Select(t => new HistorialUsuarioDTO
                    {
                        TicketId = t.Id,
                        Titulo = t.Titulo,
                        TipoProblema = t.TipoProblema,
                        Estado = t.Estado,
                        Prioridad = t.Prioridad,
                        FechaCreacion = t.FechaCreacion,
                        FechaResolucion = t.FechaResolucion,
                        TecnicoAsignado = t.TecnicoAsignado != null ? t.TecnicoAsignado.NombreCompleto : "No asignado",
                        TiempoResolucion = t.FechaResolucion.HasValue ?
                            (t.FechaResolucion.Value - t.FechaCreacion) : (TimeSpan?)null,
                        ComentarioResolucion = t.Historial
                            .FirstOrDefault(h => h.Accion.Contains("resuelto")) != null ?
                            t.Historial.FirstOrDefault(h => h.Accion.Contains("resuelto"))!.Comentario : null,
                        ComentarioCancelacion = t.Historial
                            .FirstOrDefault(h => h.Accion.Contains("cancelado")) != null ?
                            t.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado"))!.Comentario : null
                    })
                    .ToListAsync();

                return Ok(ticketsUsuario);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener historial del usuario para el ticket {TicketId}", id);
                return StatusCode(500, "Error interno del servidor");
            }
        }

        [HttpPost]
        public async Task<ActionResult<TicketDTO>> CrearTicket([FromBody] TicketCreacionDTO modelo)
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            try
            {
                var ticket = await _ticketService.CrearTicket(modelo, usuarioId);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = ticket.Id }, ticket);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarTicket(int id, [FromBody] TicketActualizacionDTO modelo)
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            try
            {
                await _ticketService.ActualizarTicket(id, modelo, usuarioId);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPut("{id}/cancelar")]
        public async Task<IActionResult> CancelarTicket(int id, [FromBody] CancelarTicketDTO modelo)
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            try
            {
                await _ticketService.CancelarTicket(id, usuarioId, modelo.Comentario);

                // Devolver NoContent() en lugar de Ok() para respuestas vacías
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("estadisticas")]
        public async Task<ActionResult<EstadisticasTicketsDTO>> GetEstadisticas(
            [FromQuery] string periodo = "semana")
        {
            try
            {
                var estadisticas = await _ticketService.ObtenerEstadisticasAsync(periodo);
                return Ok(estadisticas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("tipos-problema")]
        public ActionResult<List<TipoProblemaDTO>> GetTiposProblema()
        {
            var tipos = new List<TipoProblemaDTO>
            {
                new() { Id = 1, Nombre = "Impresora", Icono = "🖨️" },
                new() { Id = 2, Nombre = "Red", Icono = "🌐" },
                new() { Id = 3, Nombre = "Software", Icono = "💻" },
                new() { Id = 4, Nombre = "Hardware", Icono = "🔧" },
                new() { Id = 5, Nombre = "Internet", Icono = "📶" },
                new() { Id = 6, Nombre = "Equipo lento", Icono = "🐢" }
            };
            return Ok(tipos);
        }

        [HttpPut("{id}/asignar")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> AsignarTicketATecnico(int id, [FromBody] AsignarTicketDTO modelo)
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            try
            {
                await _ticketService.AsignarTicketATecnico(id, modelo.TecnicoId, usuarioId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}/resolver")]
        [Authorize(Roles = "Tecnico,Admin")]
        public async Task<IActionResult> MarcarComoResuelto(
            [FromRoute] int id,
            [FromBody] ResolverTicketDTO modelo)
        {
            var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(usuarioId))
            {
                return BadRequest("Usuario no identificado");
            }

            try
            {
                await _ticketService.MarcarComoResueltoAsync(id, modelo.Comentario, usuarioId);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}