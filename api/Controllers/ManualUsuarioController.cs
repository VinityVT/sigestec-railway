using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System.Security.Claims;

namespace SigestecApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ManualUsuarioController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ManualUsuarioController> _logger;

        public ManualUsuarioController(
            ApplicationDbContext context,
            ILogger<ManualUsuarioController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("ultimo-activo")]
        public async Task<ActionResult<ManualUsuarioInfoDTO>> ObtenerUltimoManualActivo()
        {
            try
            {
                var manual = await _context.ManualesUsuario
                    .Where(m => m.Activo)
                    .OrderByDescending(m => m.FechaSubida)
                    .Select(m => new ManualUsuarioInfoDTO
                    {
                        Id = m.Id,
                        NombreArchivo = m.NombreArchivo,
                        TipoContenido = m.TipoContenido,
                        Tamaño = m.Tamaño,
                        FechaSubida = m.FechaSubida,
                        UsuarioSubioNombre = m.UsuarioSubioNombre,
                        Version = m.Version,
                        Activo = m.Activo
                    })
                    .FirstOrDefaultAsync();

                if (manual == null)
                {
                    return NotFound(new { message = "No hay manual de usuario disponible" });
                }

                return Ok(manual);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el manual activo");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpGet("descargar/{id}")]
        public async Task<IActionResult> DescargarManual(int id)
        {
            try
            {
                var manual = await _context.ManualesUsuario
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (manual == null)
                {
                    return NotFound(new { message = "Manual no encontrado" });
                }

                return File(manual.Contenido, manual.TipoContenido, manual.NombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al descargar manual con ID: {ManualId}", id);
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpGet("descargar-ultimo")]
        public async Task<IActionResult> DescargarUltimoManual()
        {
            try
            {
                var manual = await _context.ManualesUsuario
                    .Where(m => m.Activo)
                    .OrderByDescending(m => m.FechaSubida)
                    .FirstOrDefaultAsync();

                if (manual == null)
                {
                    return NotFound(new { message = "No hay manual de usuario disponible" });
                }

                return File(manual.Contenido, manual.TipoContenido, manual.NombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al descargar el último manual");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("subir")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ManualUsuarioInfoDTO>> SubirManual([FromForm] SubirManualDTO modelo)
        {
            try
            {
                _logger.LogInformation("Iniciando subida de manual. Archivo: {FileName}", modelo.Archivo?.FileName);

                // Validaciones básicas
                if (modelo.Archivo == null || modelo.Archivo.Length == 0)
                {
                    return BadRequest(new { message = "El archivo no puede estar vacío" });
                }

                // Solo validar que sea PDF
                if (!modelo.Archivo.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = "Solo se permiten archivos PDF" });
                }

                // Tamaño máximo 25MB (más generoso)
                if (modelo.Archivo.Length > 25 * 1024 * 1024)
                {
                    return BadRequest(new { message = "El archivo no puede ser mayor a 25MB" });
                }

                // ✅ SIMPLIFICADO: Sin transacciones complejas
                // Desactivar manuales anteriores si existen
                var manualesActivos = await _context.ManualesUsuario
                    .Where(m => m.Activo)
                    .ToListAsync();

                foreach (var manual in manualesActivos)
                {
                    manual.Activo = false;
                }

                // Leer el archivo
                byte[] contenido;
                using (var memoryStream = new MemoryStream())
                {
                    await modelo.Archivo.CopyToAsync(memoryStream);
                    contenido = memoryStream.ToArray();
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Administrador";

                // Crear nuevo manual
                var nuevoManual = new ManualUsuario
                {
                    NombreArchivo = modelo.Archivo.FileName,
                    TipoContenido = modelo.Archivo.ContentType,
                    Contenido = contenido,
                    Tamaño = modelo.Archivo.Length,
                    FechaSubida = DateTime.UtcNow,
                    UsuarioSubioId = userId,
                    UsuarioSubioNombre = userName,
                    Version = modelo.Version ?? "1.0",
                    Activo = true
                };

                _context.ManualesUsuario.Add(nuevoManual);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Manual subido exitosamente. ID: {Id}, Archivo: {Archivo}",
                    nuevoManual.Id, nuevoManual.NombreArchivo);

                var manualDto = new ManualUsuarioInfoDTO
                {
                    Id = nuevoManual.Id,
                    NombreArchivo = nuevoManual.NombreArchivo,
                    TipoContenido = nuevoManual.TipoContenido,
                    Tamaño = nuevoManual.Tamaño,
                    FechaSubida = nuevoManual.FechaSubida,
                    UsuarioSubioNombre = nuevoManual.UsuarioSubioNombre,
                    Version = nuevoManual.Version,
                    Activo = nuevoManual.Activo
                };

                return Ok(manualDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir manual de usuario");
                return StatusCode(500, new { message = "Error al guardar el manual en la base de datos" });
            }
        }

        [HttpGet("historial")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<ManualUsuarioInfoDTO>>> ObtenerHistorial()
        {
            try
            {
                var manuales = await _context.ManualesUsuario
                    .OrderByDescending(m => m.FechaSubida)
                    .Select(m => new ManualUsuarioInfoDTO
                    {
                        Id = m.Id,
                        NombreArchivo = m.NombreArchivo,
                        TipoContenido = m.TipoContenido,
                        Tamaño = m.Tamaño,
                        FechaSubida = m.FechaSubida,
                        UsuarioSubioNombre = m.UsuarioSubioNombre,
                        Version = m.Version,
                        Activo = m.Activo
                    })
                    .ToListAsync();

                return Ok(manuales);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener historial de manuales");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }
    }
}