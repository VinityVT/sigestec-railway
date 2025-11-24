using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;

namespace SIGESTEC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ConfiguracionController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ConfiguracionController> _logger;

        public ConfiguracionController(ApplicationDbContext context, ILogger<ConfiguracionController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("{clave}")]
        public async Task<ActionResult<ConfiguracionSistemaDTO>> GetConfiguracion(string clave)
        {
            try
            {
                var configuracion = await _context.ConfiguracionesSistema
                    .FirstOrDefaultAsync(c => c.Clave == clave);

                if (configuracion == null)
                {
                    // Si no existe, crear una por defecto
                    if (clave == "TelefonoSoporte")
                    {
                        configuracion = new ConfiguracionSistema
                        {
                            Clave = "TelefonoSoporte",
                            Valor = "555-123-4567",
                            Descripcion = "Número de teléfono para contacto de soporte técnico",
                            FechaCreacion = DateTime.UtcNow,
                            FechaActualizacion = DateTime.UtcNow
                        };
                        _context.ConfiguracionesSistema.Add(configuracion);
                        await _context.SaveChangesAsync();
                    }
                    else
                    {
                        return NotFound();
                    }
                }

                return Ok(new ConfiguracionSistemaDTO
                {
                    Clave = configuracion.Clave,
                    Valor = configuracion.Valor,
                    Descripcion = configuracion.Descripcion
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener configuración");
                return StatusCode(500, "Error interno del servidor");
            }
        }

        [HttpPut]
        public async Task<IActionResult> ActualizarConfiguracion([FromBody] ActualizarConfiguracionDTO dto)
        {
            try
            {
                var configuracion = await _context.ConfiguracionesSistema
                    .FirstOrDefaultAsync(c => c.Clave == dto.Clave);

                if (configuracion == null)
                {
                    configuracion = new ConfiguracionSistema
                    {
                        Clave = dto.Clave,
                        Valor = dto.Valor,
                        FechaCreacion = DateTime.UtcNow,
                        FechaActualizacion = DateTime.UtcNow
                    };
                    _context.ConfiguracionesSistema.Add(configuracion);
                }
                else
                {
                    configuracion.Valor = dto.Valor;
                    configuracion.FechaActualizacion = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return Ok(new { message = "Configuración actualizada correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar configuración");
                return StatusCode(500, "Error interno del servidor");
            }
        }
    }
}