// Controllers/InventarioController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SigestecApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class InventarioController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<InventarioController> _logger;

        public InventarioController(ApplicationDbContext context, ILogger<InventarioController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<InventarioDTO>>> ObtenerTodos()
        {
            try
            {
                var articulos = await _context.Inventarios
                    .OrderBy(i => i.Nombre)
                    .ToListAsync();

                var dtos = articulos.Select(a => new InventarioDTO
                {
                    Id = a.Id,
                    Nombre = a.Nombre,
                    Categoria = a.Categoria,
                    Descripcion = a.Descripcion,
                    StockActual = a.StockActual,
                    FechaRegistro = a.FechaRegistro,
                    FechaActualizacion = a.FechaActualizacion
                }).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener artículos del inventario");
                return StatusCode(500, new { message = "Error interno al obtener el inventario" });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<ActionResult<InventarioDTO>> CrearArticulo([FromBody] InventarioCreacionDTO modelo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Datos inválidos", errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                // Convertir categoría de display a valor interno si es necesario
                string categoriaValida = modelo.Categoria;
                if (CategoriasInventario.DisplayValues.ContainsKey(modelo.Categoria))
                {
                    categoriaValida = CategoriasInventario.DisplayValues[modelo.Categoria];
                }

                // Validar que la categoría sea válida
                if (!CategoriasInventario.Todas.Contains(categoriaValida))
                {
                    return BadRequest(new
                    {
                        message = "Categoría no válida",
                        categoriaRecibida = modelo.Categoria,
                        categoriasValidas = CategoriasInventario.Todas
                    });
                }

                var articulo = new Inventario
                {
                    Nombre = modelo.Nombre,
                    Categoria = categoriaValida, // Usar la categoría convertida
                    Descripcion = modelo.Descripcion,
                    StockActual = modelo.StockActual,
                    FechaRegistro = DateTime.UtcNow,
                    FechaActualizacion = DateTime.UtcNow
                };

                _context.Inventarios.Add(articulo);
                await _context.SaveChangesAsync();

                var dto = new InventarioDTO
                {
                    Id = articulo.Id,
                    Nombre = articulo.Nombre,
                    Categoria = articulo.Categoria,
                    Descripcion = articulo.Descripcion,
                    StockActual = articulo.StockActual,
                    FechaRegistro = articulo.FechaRegistro,
                    FechaActualizacion = articulo.FechaActualizacion
                };

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear artículo de inventario");
                return StatusCode(500, new { message = "Error interno al crear el artículo" });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> ActualizarArticulo(int id, [FromBody] InventarioCreacionDTO modelo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Datos inválidos", errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                // Convertir categoría de display a valor interno si es necesario
                string categoriaValida = modelo.Categoria;
                if (CategoriasInventario.DisplayValues.ContainsKey(modelo.Categoria))
                {
                    categoriaValida = CategoriasInventario.DisplayValues[modelo.Categoria];
                }

                // Validar que la categoría sea válida
                if (!CategoriasInventario.Todas.Contains(categoriaValida))
                {
                    return BadRequest(new
                    {
                        message = "Categoría no válida",
                        categoriaRecibida = modelo.Categoria,
                        categoriasValidas = CategoriasInventario.Todas
                    });
                }

                var articulo = await _context.Inventarios.FindAsync(id);
                if (articulo == null)
                    return NotFound(new { success = false, message = "Artículo no encontrado" });

                articulo.Nombre = modelo.Nombre;
                articulo.Categoria = categoriaValida; // Usar la categoría convertida
                articulo.Descripcion = modelo.Descripcion;
                articulo.FechaActualizacion = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Artículo actualizado correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar artículo {ArticuloId}", id);
                return StatusCode(500, new { message = "Error interno al actualizar el artículo" });
            }
        }

        [HttpPost("ajustar-stock")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<IActionResult> AjustarStock([FromBody] AjusteStockDTO modelo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Datos inválidos", errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                var articulo = await _context.Inventarios.FindAsync(modelo.ArticuloId);
                if (articulo == null)
                    return NotFound(new { success = false, message = "Artículo no encontrado" });

                // Actualizar stock
                articulo.StockActual = modelo.NuevoStock;
                articulo.FechaActualizacion = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Stock actualizado correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al ajustar stock del artículo {ArticuloId}", modelo.ArticuloId);
                return StatusCode(500, new { message = "Error interno al ajustar el stock" });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EliminarArticulo(int id)
        {
            try
            {
                var articulo = await _context.Inventarios.FindAsync(id);
                if (articulo == null)
                    return NotFound(new { success = false, message = "Artículo no encontrado" });

                _context.Inventarios.Remove(articulo);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Artículo eliminado correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar artículo {ArticuloId}", id);
                return StatusCode(500, new { message = "Error interno al eliminar el artículo" });
            }
        }
    }
}