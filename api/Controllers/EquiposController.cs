using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Services;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Linq;
using System;

namespace SigestecApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EquiposController : ControllerBase
    {
        private readonly IEquipoService _equipoService;
        private readonly ILogger<EquiposController> _logger;

        public EquiposController(
            IEquipoService equipoService,
            ILogger<EquiposController> logger)
        {
            _equipoService = equipoService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<EquipoDTO>>> ObtenerTodos()
        {
            var equipos = await _equipoService.ObtenerTodos();
            return Ok(equipos);
        }

        [HttpGet("disponibles")]
        public async Task<ActionResult<List<EquipoDTO>>> ObtenerDisponibles()
        {
            var equipos = await _equipoService.ObtenerEquiposDisponibles();
            return Ok(equipos);
        }

        [HttpGet("por-estado/{estado}")]
        public async Task<ActionResult<List<EquipoDTO>>> ObtenerPorEstado(string estado)
        {
            var equipos = await _equipoService.ObtenerEquiposPorEstado(estado);
            return Ok(equipos);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<EquipoDTO>> ObtenerPorId(int id)
        {
            var equipo = await _equipoService.ObtenerPorId(id);
            if (equipo == null) return NotFound();
            return Ok(equipo);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<ActionResult<EquipoDTO>> CrearEquipo([FromBody] EquipoCreacionDTO modelo)
        {
            try
            {
                var equipo = await _equipoService.CrearEquipo(modelo);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = equipo.Id }, equipo);
            }
            catch (System.ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { message = "Error interno del servidor al crear el equipo", details = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> ActualizarEquipo(int id, [FromBody] EquipoCreacionDTO modelo)
        {
            try
            {
                var result = await _equipoService.ActualizarEquipo(id, modelo);
                if (!result) return NotFound();
                return NoContent();
            }
            catch (System.ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}/estado")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> CambiarEstadoEquipo(int id, [FromBody] CambiarEstadoDTO estadoDto)
        {
            try
            {
                var result = await _equipoService.CambiarEstadoEquipo(id, estadoDto.Estado);
                if (!result)
                    return NotFound(new { success = false, message = "Equipo no encontrado" });

                return Ok(new { success = true, message = $"Estado del equipo cambiado a {estadoDto.Estado} correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error al cambiar el estado del equipo",
                    error = ex.Message
                });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EliminarEquipo(int id)
        {
            var result = await _equipoService.EliminarEquipo(id);
            if (!result) return NotFound();
            return NoContent();
        }

        [HttpGet("{equipoId}/historial")]
        public async Task<ActionResult<List<HistorialIncidenteDTO>>> ObtenerHistorial(int equipoId)
        {
            var historial = await _equipoService.ObtenerHistorialPorEquipo(equipoId);
            return Ok(historial);
        }

        [HttpGet("historial/por-estado/{estado}")]
        public async Task<ActionResult<List<HistorialIncidenteDTO>>> ObtenerHistorialPorEstado(string estado)
        {
            var historial = await _equipoService.ObtenerHistorialPorEstado(estado);
            return Ok(historial);
        }

        [HttpPost("{equipoId}/historial")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<ActionResult<HistorialIncidenteDTO>> AgregarIncidente(
            int equipoId,
            [FromBody] HistorialIncidenteCreacionDTO incidente)
        {
            try
            {
                if (incidente == null)
                {
                    return BadRequest(new { message = "Los datos del incidente no pueden ser nulos" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Datos del incidente inválidos", errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                var nuevoIncidente = await _equipoService.AgregarIncidente(equipoId, incidente);
                if (nuevoIncidente == null)
                {
                    return NotFound(new { message = "Equipo no encontrado" });
                }

                return CreatedAtAction(nameof(ObtenerHistorial), new { equipoId }, nuevoIncidente);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al agregar incidente al equipo {EquipoId}", equipoId);
                return StatusCode(500, new { message = "Error interno al agregar el incidente", details = ex.Message });
            }
        }

        [HttpPut("historial/{incidenteId}")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> ActualizarIncidente(
            int incidenteId,
            [FromBody] HistorialIncidenteCreacionDTO incidente)
        {
            var result = await _equipoService.ActualizarIncidente(incidenteId, incidente);
            if (!result) return NotFound();
            return NoContent();
        }

        [HttpGet("componentes/{componenteId}")]
        public async Task<ActionResult<ComponenteDTO>> ObtenerComponente(int componenteId)
        {
            var componente = await _equipoService.ObtenerComponentePorId(componenteId);
            if (componente == null) return NotFound();
            return Ok(componente);
        }

        [HttpPut("componentes/{componenteId}")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> ActualizarComponente(
            int componenteId,
            [FromBody] ComponenteCreacionDTO modelo)
        {
            var result = await _equipoService.ActualizarComponente(componenteId, modelo);
            if (!result) return NotFound();
            return NoContent();
        }

        [HttpPut("componentes/{componenteId}/estado")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> CambiarEstadoComponente(
            int componenteId,
            [FromBody] CambiarEstadoDTO estadoDto)
        {
            var result = await _equipoService.CambiarEstadoComponente(componenteId, estadoDto.Estado);
            if (!result) return NotFound();
            return NoContent();
        }

        // ENDPOINT PARA REVISAR INCIDENTE - CORREGIDO
        [HttpPost("historial/{incidenteId}/revisar")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> RevisarIncidente(int incidenteId, [FromBody] RevisarIncidenteDTO modelo)
        {
            try
            {
                if (modelo == null)
                {
                    return BadRequest(new { success = false, message = "Los datos de revisión no pueden ser nulos" });
                }

                if (string.IsNullOrWhiteSpace(modelo.Comentario))
                {
                    return BadRequest(new { success = false, message = "El comentario de revisión es requerido" });
                }

                // Obtener el usuario actual
                var usuarioActual = User.Identity?.Name ?? "Sistema";

                var result = await _equipoService.RevisarIncidente(incidenteId, modelo.Comentario, usuarioActual);

                if (!result)
                {
                    return NotFound(new { success = false, message = "Incidente no encontrado" });
                }

                // Obtener el equipoId para calcular incidentes no revisados
                var incidenteActualizado = await _equipoService.ObtenerIncidentePorId(incidenteId);
                var incidentesNoRevisados = 0;

                if (incidenteActualizado != null)
                {
                    incidentesNoRevisados = await _equipoService.ObtenerCountIncidentesNoRevisados(incidenteActualizado.EquipoId);
                }

                return Ok(new
                {
                    success = true,
                    message = "Incidente marcado como revisado correctamente",
                    fechaRevision = DateTime.Now,
                    revisadoPor = usuarioActual,
                    incidentesNoRevisados = incidentesNoRevisados
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al revisar el incidente {IncidenteId}", incidenteId);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno al revisar el incidente",
                    details = ex.Message
                });
            }
        }

        [HttpGet("{equipoId}/incidentes-no-revisados")]
        public async Task<ActionResult<int>> ObtenerCountIncidentesNoRevisados(int equipoId)
        {
            var count = await _equipoService.ObtenerCountIncidentesNoRevisados(equipoId);
            return Ok(count);
        }
    }
}