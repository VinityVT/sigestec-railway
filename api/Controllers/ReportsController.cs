using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Services;
using System;
using System.Threading.Tasks;

namespace SIGESTEC.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
        {
            _reportService = reportService;
            _logger = logger;
        }

        [HttpPost("export")]
        [RequestFormLimits(MultipartBodyLengthLimit = 104857600)] // 100MB
        [RequestSizeLimit(104857600)] // 100MB
        public async Task<IActionResult> ExportReport([FromBody] ReportRequestDTO request)
        {
            try
            {
                _logger.LogInformation("Solicitando exportación de reporte: {ReportType}, Formato: {Format}", request.ReportType, request.Format);

                // Configurar timeout más largo para reportes
                var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5)); // 5 minutos timeout

                var fileContents = await _reportService.GenerateReportAsync(request);
                var contentType = request.Format == "PDF" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                var fileExtension = request.Format == "PDF" ? "pdf" : "xlsx";
                var fileName = $"Reporte_{request.ReportType}_{DateTime.Now:yyyyMMddHHmmss}.{fileExtension}";

                _logger.LogInformation("Reporte {ReportType} generado exitosamente, tamaño: {Size} bytes", request.ReportType, fileContents.Length);

                return File(fileContents, contentType, fileName);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Argumento inválido en solicitud de reporte");
                return BadRequest(new { message = ex.Message });
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError(ex, "Timeout generando reporte {ReportType}", request.ReportType);
                return StatusCode(408, new { message = "La generación del reporte tomó demasiado tiempo. Intente con menos datos." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar el reporte {ReportType}", request.ReportType);
                return StatusCode(500, new { message = "Error al generar el reporte", details = ex.Message });
            }
        }

        [HttpGet("export")]
        [RequestSizeLimit(104857600)] // 100MB
        public async Task<IActionResult> ExportReportGet(
            [FromQuery] string reportType,
            [FromQuery] string format = "Excel",
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string? filterBy = null,
            [FromQuery] string? filterValue = null)
        {
            try
            {
                _logger.LogInformation("Solicitando exportación GET de reporte: {ReportType}, Formato: {Format}", reportType, format);

                var request = new ReportRequestDTO
                {
                    ReportType = reportType,
                    Format = format,
                    StartDate = startDate,
                    EndDate = endDate,
                    FilterBy = filterBy,
                    FilterValue = filterValue
                };

                // Configurar timeout más largo para reportes
                var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

                var fileContents = await _reportService.GenerateReportAsync(request);
                var contentType = format == "PDF" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                var fileExtension = format == "PDF" ? "pdf" : "xlsx";
                var fileName = $"Reporte_{reportType}_{DateTime.Now:yyyyMMddHHmmss}.{fileExtension}";

                _logger.LogInformation("Reporte GET {ReportType} generado exitosamente, tamaño: {Size} bytes", reportType, fileContents.Length);

                return File(fileContents, contentType, fileName);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Argumento inválido en solicitud GET de reporte");
                return BadRequest(new { message = ex.Message });
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError(ex, "Timeout generando reporte GET {ReportType}", reportType);
                return StatusCode(408, new { message = "La generación del reporte tomó demasiado tiempo. Intente con menos datos." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar el reporte GET {ReportType}", reportType);
                return StatusCode(500, new { message = "Error al generar el reporte", details = ex.Message });
            }
        }

        [HttpGet("tickets/export")]
        [RequestSizeLimit(104857600)] // 100MB
        public async Task<IActionResult> ExportTicketsReport(
            [FromQuery] string format = "Excel",
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string? filterBy = null,
            [FromQuery] string? filterValue = null)
        {
            return await ExportReportGet("Tickets", format, startDate, endDate, filterBy, filterValue);
        }

        [HttpGet("equipos/export")]
        [RequestSizeLimit(104857600)] // 100MB
        public async Task<IActionResult> ExportEquiposReport(
            [FromQuery] string format = "Excel",
            [FromQuery] string? filterBy = null,
            [FromQuery] string? filterValue = null)
        {
            return await ExportReportGet("Equipos", format, null, null, filterBy, filterValue);
        }

        [HttpGet("inventario/export")]
        [RequestSizeLimit(104857600)] // 100MB
        public async Task<IActionResult> ExportInventarioReport([FromQuery] string format = "Excel")
        {
            return await ExportReportGet("Inventario", format);
        }
    }
}
