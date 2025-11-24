using AutoMapper;
using ClosedXML.Excel;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ReportService> _logger;

        public ReportService(ApplicationDbContext context, IMapper mapper, IMemoryCache cache, ILogger<ReportService> logger)
        {
            _context = context;
            _mapper = mapper;
            _cache = cache;
            _logger = logger;
        }

        public async Task<byte[]> GenerateReportAsync(ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();
            _logger.LogInformation("Iniciando generación de reporte: {ReportType}, Formato: {Format}", request.ReportType, request.Format);

            try
            {
                byte[] result = request.ReportType switch
                {
                    "Tickets" => await GenerateTicketsReportAsync(request),
                    "Equipos" => await GenerateEquiposReportAsync(request),
                    "Inventario" => await GenerateInventarioReportAsync(request),
                    _ => throw new ArgumentException("Tipo de reporte no válido")
                };

                stopwatch.Stop();
                _logger.LogInformation("Reporte {ReportType} generado en {ElapsedMs}ms", request.ReportType, stopwatch.ElapsedMilliseconds);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generando reporte {ReportType}", request.ReportType);
                throw;
            }
        }

        public async Task<byte[]> GenerateTicketsReportAsync(ReportRequestDTO request)
        {
            var cacheKey = $"tickets_report_{request.Format}_{request.StartDate?.ToString("yyyyMMdd")}_{request.EndDate?.ToString("yyyyMMdd")}_{request.FilterBy}_{request.FilterValue}";

            if (_cache.TryGetValue(cacheKey, out byte[] cachedReport))
            {
                _logger.LogInformation("Reporte de tickets recuperado de cache: {CacheKey}", cacheKey);
                return cachedReport;
            }

            var stopwatch = Stopwatch.StartNew();

            // Consulta optimizada - solo campos necesarios
            var query = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Usuario)
                .Include(t => t.TecnicoAsignado)
                .AsQueryable();

            // Aplicar filtros
            if (request.StartDate.HasValue)
            {
                var startDate = request.StartDate.Value.Date;
                query = query.Where(t => t.FechaCreacion >= startDate);
            }

            if (request.EndDate.HasValue)
            {
                var endDate = request.EndDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(t => t.FechaCreacion <= endDate);
            }

            if (!string.IsNullOrEmpty(request.FilterBy) && !string.IsNullOrEmpty(request.FilterValue))
            {
                query = request.FilterBy.ToLower() switch
                {
                    "estado" => query.Where(t => t.Estado == request.FilterValue),
                    "tipo" => query.Where(t => t.TipoProblema == request.FilterValue),
                    "prioridad" => query.Where(t => t.Prioridad == request.FilterValue),
                    _ => query
                };
            }

            // Limitar a 10,000 registros máximo para evitar timeout
            var tickets = await query
                .OrderByDescending(t => t.FechaCreacion)
                .Take(10000)
                .Select(t => new
                {
                    t.Id,
                    t.Titulo,
                    t.Descripcion,
                    t.TipoProblema,
                    UsuarioNombre = t.Usuario != null ? t.Usuario.NombreCompleto : "N/A",
                    TecnicoNombre = t.TecnicoAsignado != null ? t.TecnicoAsignado.NombreCompleto : "No asignado",
                    t.FechaCreacion,
                    t.FechaResolucion,
                    t.Estado,
                    t.Prioridad
                })
                .ToListAsync();

            stopwatch.Stop();
            _logger.LogInformation("Consulta de tickets tomó: {ElapsedMs}ms, Registros: {Count}", stopwatch.ElapsedMilliseconds, tickets.Count);

            byte[] reportBytes;
            if (request.Format == "PDF")
            {
                reportBytes = GenerateTicketsPdf(tickets, request);
            }
            else
            {
                reportBytes = GenerateTicketsExcel(tickets, request);
            }

            // Cache por 5 minutos
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(5))
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10));

            _cache.Set(cacheKey, reportBytes, cacheOptions);

            return reportBytes;
        }

        public async Task<byte[]> GenerateEquiposReportAsync(ReportRequestDTO request)
        {
            var cacheKey = $"equipos_report_{request.Format}_{request.FilterBy}_{request.FilterValue}";

            if (_cache.TryGetValue(cacheKey, out byte[] cachedReport))
            {
                _logger.LogInformation("Reporte de equipos recuperado de cache: {CacheKey}", cacheKey);
                return cachedReport;
            }

            var stopwatch = Stopwatch.StartNew();

            // Consulta optimizada para equipos
            var query = _context.Equipos
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrEmpty(request.FilterBy) && !string.IsNullOrEmpty(request.FilterValue))
            {
                query = request.FilterBy.ToLower() switch
                {
                    "estado" => query.Where(e => e.Estado == request.FilterValue),
                    "tipo" => query.Where(e => e.Tipo == request.FilterValue),
                    _ => query
                };
            }

            var equipos = await query
                .OrderBy(e => e.Estado)
                .ThenBy(e => e.Tipo)
                .Select(e => new
                {
                    e.Id,
                    e.NumeroSerie,
                    e.Modelo,
                    e.Marca,
                    e.Tipo,
                    e.FechaAdquisicion,
                    e.Estado,
                    e.Descripcion,
                    ComponentesCount = e.Componentes.Count,
                    IncidentesCount = e.HistorialIncidentes.Count
                })
                .ToListAsync();

            stopwatch.Stop();
            _logger.LogInformation("Consulta de equipos tomó: {ElapsedMs}ms, Registros: {Count}", stopwatch.ElapsedMilliseconds, equipos.Count);

            byte[] reportBytes;
            if (request.Format == "PDF")
            {
                reportBytes = GenerateEquiposPdf(equipos, request);
            }
            else
            {
                reportBytes = GenerateEquiposExcel(equipos, request);
            }

            // Cache por 10 minutos (datos de equipos cambian menos frecuentemente)
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(10))
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(30));

            _cache.Set(cacheKey, reportBytes, cacheOptions);

            return reportBytes;
        }

        public async Task<byte[]> GenerateInventarioReportAsync(ReportRequestDTO request)
        {
            var cacheKey = $"inventario_report_{request.Format}";

            if (_cache.TryGetValue(cacheKey, out byte[] cachedReport))
            {
                _logger.LogInformation("Reporte de inventario recuperado de cache: {CacheKey}", cacheKey);
                return cachedReport;
            }

            var stopwatch = Stopwatch.StartNew();

            // CONSULTA CORREGIDA: Usar la tabla Inventario en lugar de Equipos
            var query = _context.Inventarios
                .AsNoTracking()
                .AsQueryable();

            var inventario = await query
                .OrderBy(i => i.Categoria)
                .ThenBy(i => i.Nombre)
                .Select(i => new
                {
                    i.Id,
                    i.Nombre,
                    i.Categoria,
                    i.Descripcion,
                    i.StockActual,
                    i.FechaRegistro,
                    i.FechaActualizacion
                })
                .ToListAsync();

            stopwatch.Stop();
            _logger.LogInformation("Consulta de inventario tomó: {ElapsedMs}ms, Registros: {Count}",
                stopwatch.ElapsedMilliseconds, inventario.Count);

            byte[] reportBytes;
            if (request.Format == "PDF")
            {
                reportBytes = GenerateInventarioPdf(inventario, request);
            }
            else
            {
                reportBytes = GenerateInventarioExcel(inventario, request);
            }

            // Cache por 10 minutos
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(10))
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(30));

            _cache.Set(cacheKey, reportBytes, cacheOptions);

            return reportBytes;
        }

        private byte[] GenerateTicketsExcel(IEnumerable<object> tickets, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Tickets");

            // Optimizar rendimiento de Excel
            workbook.CalculationOnSave = false;

            // Título
            worksheet.Cell(1, 1).Value = $"Reporte de Tickets - {DateTime.Now:yyyy-MM-dd}";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, 10).Merge();

            // Información de filtros
            int currentRow = 3;
            if (request.StartDate.HasValue || request.EndDate.HasValue || !string.IsNullOrEmpty(request.FilterValue))
            {
                worksheet.Cell(currentRow, 1).Value = "Filtros aplicados:";
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;

                if (request.StartDate.HasValue)
                {
                    worksheet.Cell(currentRow, 1).Value = $"Desde: {request.StartDate.Value:yyyy-MM-dd}";
                    currentRow++;
                }

                if (request.EndDate.HasValue)
                {
                    worksheet.Cell(currentRow, 1).Value = $"Hasta: {request.EndDate.Value:yyyy-MM-dd}";
                    currentRow++;
                }

                if (!string.IsNullOrEmpty(request.FilterValue))
                {
                    worksheet.Cell(currentRow, 1).Value = $"{request.FilterBy}: {request.FilterValue}";
                    currentRow++;
                }
                currentRow++;
            }

            // Encabezados de tabla
            var headerRow = currentRow;
            string[] headers = { "ID", "Título", "Descripción", "Tipo de Problema", "Usuario", "Técnico Asignado", "Fecha Creación", "Fecha Resolución", "Estado", "Prioridad" };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            var headerRange = worksheet.Range(headerRow, 1, headerRow, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Datos
            int rowNum = headerRow + 1;
            foreach (var ticket in tickets)
            {
                var ticketDict = (IDictionary<string, object>)ToDictionary(ticket);

                worksheet.Cell(rowNum, 1).Value = ticketDict.ContainsKey("Id") ? ticketDict["Id"]?.ToString() : "";
                worksheet.Cell(rowNum, 2).Value = ticketDict.ContainsKey("Titulo") ? ticketDict["Titulo"]?.ToString() : "";
                worksheet.Cell(rowNum, 3).Value = ticketDict.ContainsKey("Descripcion") ? ticketDict["Descripcion"]?.ToString() : "";
                worksheet.Cell(rowNum, 4).Value = ticketDict.ContainsKey("TipoProblema") ? ticketDict["TipoProblema"]?.ToString() : "";
                worksheet.Cell(rowNum, 5).Value = ticketDict.ContainsKey("UsuarioNombre") ? ticketDict["UsuarioNombre"]?.ToString() : "";
                worksheet.Cell(rowNum, 6).Value = ticketDict.ContainsKey("TecnicoNombre") ? ticketDict["TecnicoNombre"]?.ToString() : "";
                worksheet.Cell(rowNum, 7).Value = ticketDict.ContainsKey("FechaCreacion") ? ticketDict["FechaCreacion"]?.ToString() : "";
                worksheet.Cell(rowNum, 8).Value = ticketDict.ContainsKey("FechaResolucion") ? ticketDict["FechaResolucion"]?.ToString() : "";
                worksheet.Cell(rowNum, 9).Value = ticketDict.ContainsKey("Estado") ? ticketDict["Estado"]?.ToString() : "";
                worksheet.Cell(rowNum, 10).Value = ticketDict.ContainsKey("Prioridad") ? ticketDict["Prioridad"]?.ToString() : "";

                rowNum++;
            }

            // Ajustar columnas solo al final para mejor rendimiento
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            stopwatch.Stop();
            _logger.LogInformation("Generación Excel tickets tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return stream.ToArray();
        }

        private byte[] GenerateTicketsPdf(IEnumerable<object> tickets, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 10, 10, 10, 10);
            var writer = PdfWriter.GetInstance(document, memoryStream);

            document.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, BaseColor.BLACK);
            var title = new Paragraph($"Reporte de Tickets - {DateTime.Now:yyyy-MM-dd}", titleFont);
            title.Alignment = Element.ALIGN_CENTER;
            document.Add(title);

            if (request.StartDate.HasValue || request.EndDate.HasValue || !string.IsNullOrEmpty(request.FilterValue))
            {
                var filters = new Paragraph("Filtros aplicados:", FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK));

                if (request.StartDate.HasValue)
                    filters.Add(new Chunk($" Desde: {request.StartDate.Value:yyyy-MM-dd}", FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK)));

                if (request.EndDate.HasValue)
                    filters.Add(new Chunk($" Hasta: {request.EndDate.Value:yyyy-MM-dd}", FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK)));

                if (!string.IsNullOrEmpty(request.FilterValue))
                    filters.Add(new Chunk($" {request.FilterBy}: {request.FilterValue}", FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK)));

                document.Add(filters);
            }

            document.Add(new Paragraph(" "));

            var table = new PdfPTable(10)
            {
                WidthPercentage = 100,
                SpacingBefore = 10f,
                SpacingAfter = 10f
            };

            // Configurar anchos de columnas
            float[] columnWidths = { 5f, 15f, 20f, 10f, 10f, 10f, 10f, 10f, 8f, 7f };
            table.SetWidths(columnWidths);

            var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
            AddCell(table, "ID", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Título", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Descripción", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Tipo", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Usuario", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Técnico", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Creación", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Resolución", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Estado", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Prioridad", headerFont, BaseColor.DARK_GRAY);

            var dataFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.BLACK);
            foreach (var ticket in tickets)
            {
                var ticketDict = (IDictionary<string, object>)ToDictionary(ticket);

                AddCell(table, ticketDict.ContainsKey("Id") ? ticketDict["Id"]?.ToString() : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("Titulo") ? TruncateString(ticketDict["Titulo"]?.ToString(), 30) : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("Descripcion") ? TruncateString(ticketDict["Descripcion"]?.ToString(), 50) : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("TipoProblema") ? ticketDict["TipoProblema"]?.ToString() : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("UsuarioNombre") ? ticketDict["UsuarioNombre"]?.ToString() : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("TecnicoNombre") ? ticketDict["TecnicoNombre"]?.ToString() : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("FechaCreacion") ? FormatDate(ticketDict["FechaCreacion"]?.ToString()) : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("FechaResolucion") ? FormatDate(ticketDict["FechaResolucion"]?.ToString()) : "N/A", dataFont);
                AddCell(table, ticketDict.ContainsKey("Estado") ? ticketDict["Estado"]?.ToString() : "", dataFont);
                AddCell(table, ticketDict.ContainsKey("Prioridad") ? ticketDict["Prioridad"]?.ToString() : "", dataFont);
            }

            document.Add(table);
            document.Close();

            stopwatch.Stop();
            _logger.LogInformation("Generación PDF tickets tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return memoryStream.ToArray();
        }

        private byte[] GenerateEquiposExcel(IEnumerable<object> equipos, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Equipos");
            workbook.CalculationOnSave = false;

            // Título
            worksheet.Cell(1, 1).Value = $"Reporte de Equipos - {DateTime.Now:yyyy-MM-dd}";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, 9).Merge();

            // Información de filtros
            int currentRow = 3;
            if (!string.IsNullOrEmpty(request.FilterValue))
            {
                worksheet.Cell(currentRow, 1).Value = $"Filtro aplicado: {request.FilterBy} = {request.FilterValue}";
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;
                currentRow++;
            }

            // Encabezados de tabla
            var headerRow = currentRow;
            string[] headers = { "ID", "Número de Serie", "Modelo", "Marca", "Tipo", "Fecha Adquisición", "Estado", "Componentes", "Incidentes" };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            var headerRange = worksheet.Range(headerRow, 1, headerRow, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Datos
            int rowNum = headerRow + 1;
            foreach (var equipo in equipos)
            {
                var equipoDict = (IDictionary<string, object>)ToDictionary(equipo);

                worksheet.Cell(rowNum, 1).Value = equipoDict.ContainsKey("Id") ? equipoDict["Id"]?.ToString() : "";
                worksheet.Cell(rowNum, 2).Value = equipoDict.ContainsKey("NumeroSerie") ? equipoDict["NumeroSerie"]?.ToString() : "";
                worksheet.Cell(rowNum, 3).Value = equipoDict.ContainsKey("Modelo") ? equipoDict["Modelo"]?.ToString() : "";
                worksheet.Cell(rowNum, 4).Value = equipoDict.ContainsKey("Marca") ? equipoDict["Marca"]?.ToString() : "";
                worksheet.Cell(rowNum, 5).Value = equipoDict.ContainsKey("Tipo") ? equipoDict["Tipo"]?.ToString() : "";
                worksheet.Cell(rowNum, 6).Value = equipoDict.ContainsKey("FechaAdquisicion") ? FormatDate(equipoDict["FechaAdquisicion"]?.ToString()) : "";
                worksheet.Cell(rowNum, 7).Value = equipoDict.ContainsKey("Estado") ? equipoDict["Estado"]?.ToString() : "";
                worksheet.Cell(rowNum, 8).Value = equipoDict.ContainsKey("ComponentesCount") ? equipoDict["ComponentesCount"]?.ToString() : "0";
                worksheet.Cell(rowNum, 9).Value = equipoDict.ContainsKey("IncidentesCount") ? equipoDict["IncidentesCount"]?.ToString() : "0";

                rowNum++;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            stopwatch.Stop();
            _logger.LogInformation("Generación Excel equipos tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return stream.ToArray();
        }

        private byte[] GenerateEquiposPdf(IEnumerable<object> equipos, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 10, 10, 10, 10);
            var writer = PdfWriter.GetInstance(document, memoryStream);

            document.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, BaseColor.BLACK);
            var title = new Paragraph($"Reporte de Equipos - {DateTime.Now:yyyy-MM-dd}", titleFont);
            title.Alignment = Element.ALIGN_CENTER;
            document.Add(title);

            if (!string.IsNullOrEmpty(request.FilterValue))
            {
                var filters = new Paragraph($"Filtro aplicado: {request.FilterBy} = {request.FilterValue}",
                    FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK));
                document.Add(filters);
            }

            document.Add(new Paragraph(" "));

            var table = new PdfPTable(9)
            {
                WidthPercentage = 100,
                SpacingBefore = 10f,
                SpacingAfter = 10f
            };

            float[] columnWidths = { 5f, 15f, 15f, 12f, 12f, 12f, 12f, 12f, 12f };
            table.SetWidths(columnWidths);

            var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
            AddCell(table, "ID", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Número de Serie", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Modelo", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Marca", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Tipo", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Fecha Adquisición", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Estado", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Componentes", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Incidentes", headerFont, BaseColor.DARK_GRAY);

            var dataFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.BLACK);
            foreach (var equipo in equipos)
            {
                var equipoDict = (IDictionary<string, object>)ToDictionary(equipo);

                AddCell(table, equipoDict.ContainsKey("Id") ? equipoDict["Id"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("NumeroSerie") ? equipoDict["NumeroSerie"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("Modelo") ? equipoDict["Modelo"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("Marca") ? equipoDict["Marca"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("Tipo") ? equipoDict["Tipo"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("FechaAdquisicion") ? FormatDate(equipoDict["FechaAdquisicion"]?.ToString()) : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("Estado") ? equipoDict["Estado"]?.ToString() : "", dataFont);
                AddCell(table, equipoDict.ContainsKey("ComponentesCount") ? equipoDict["ComponentesCount"]?.ToString() : "0", dataFont);
                AddCell(table, equipoDict.ContainsKey("IncidentesCount") ? equipoDict["IncidentesCount"]?.ToString() : "0", dataFont);
            }

            document.Add(table);
            document.Close();

            stopwatch.Stop();
            _logger.LogInformation("Generación PDF equipos tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return memoryStream.ToArray();
        }

        private byte[] GenerateInventarioExcel(IEnumerable<object> inventario, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Inventario");
            workbook.CalculationOnSave = false;

            // Título
            worksheet.Cell(1, 1).Value = $"Reporte de Inventario General - {DateTime.Now:yyyy-MM-dd}";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, 7).Merge();

            // Estadísticas resumen
            var totalArticulos = inventario.Count();
            var conStock = inventario.Count(i => ((dynamic)i).StockActual > 0);
            var sinStock = inventario.Count(i => ((dynamic)i).StockActual <= 0);

            worksheet.Cell(3, 1).Value = "Resumen del Inventario";
            worksheet.Cell(3, 1).Style.Font.Bold = true;
            worksheet.Cell(4, 1).Value = $"Total de Artículos: {totalArticulos}";
            worksheet.Cell(5, 1).Value = $"Con Stock: {conStock}";
            worksheet.Cell(6, 1).Value = $"Sin Stock: {sinStock}";

            // Encabezados de tabla
            var headerRow = 8;
            string[] headers = { "ID", "Nombre", "Categoría", "Descripción", "Stock Actual", "Fecha Registro", "Última Actualización" };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            var headerRange = worksheet.Range(headerRow, 1, headerRow, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Datos
            int rowNum = headerRow + 1;
            foreach (var articulo in inventario)
            {
                var articuloDict = (IDictionary<string, object>)ToDictionary(articulo);

                worksheet.Cell(rowNum, 1).Value = articuloDict.ContainsKey("Id") ? articuloDict["Id"]?.ToString() : "";
                worksheet.Cell(rowNum, 2).Value = articuloDict.ContainsKey("Nombre") ? articuloDict["Nombre"]?.ToString() : "";
                worksheet.Cell(rowNum, 3).Value = articuloDict.ContainsKey("Categoria") ? articuloDict["Categoria"]?.ToString() : "";
                worksheet.Cell(rowNum, 4).Value = articuloDict.ContainsKey("Descripcion") ? articuloDict["Descripcion"]?.ToString() : "";
                worksheet.Cell(rowNum, 5).Value = articuloDict.ContainsKey("StockActual") ? articuloDict["StockActual"]?.ToString() : "0";
                worksheet.Cell(rowNum, 6).Value = articuloDict.ContainsKey("FechaRegistro") ? FormatDate(articuloDict["FechaRegistro"]?.ToString()) : "";
                worksheet.Cell(rowNum, 7).Value = articuloDict.ContainsKey("FechaActualizacion") ? FormatDate(articuloDict["FechaActualizacion"]?.ToString()) : "";

                // Resaltar filas sin stock
                if (articuloDict.ContainsKey("StockActual") && int.TryParse(articuloDict["StockActual"]?.ToString(), out int stock) && stock <= 0)
                {
                    var rowRange = worksheet.Range(rowNum, 1, rowNum, headers.Length);
                    rowRange.Style.Fill.BackgroundColor = XLColor.LightSalmon;
                }

                rowNum++;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            stopwatch.Stop();
            _logger.LogInformation("Generación Excel inventario tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return stream.ToArray();
        }

        // Método para generar PDF de inventario - CORREGIDO
        private byte[] GenerateInventarioPdf(IEnumerable<object> inventario, ReportRequestDTO request)
        {
            var stopwatch = Stopwatch.StartNew();

            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 10, 10, 10, 10);
            var writer = PdfWriter.GetInstance(document, memoryStream);

            document.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, BaseColor.BLACK);
            var title = new Paragraph($"Reporte de Inventario General - {DateTime.Now:yyyy-MM-dd}", titleFont);
            title.Alignment = Element.ALIGN_CENTER;
            document.Add(title);

            // Estadísticas resumen
            var totalArticulos = inventario.Count();
            var conStock = inventario.Count(i => ((dynamic)i).StockActual > 0);
            var sinStock = inventario.Count(i => ((dynamic)i).StockActual <= 0);

            var summary = new Paragraph($"Resumen: Total: {totalArticulos} | Con Stock: {conStock} | Sin Stock: {sinStock}",
                FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK));
            document.Add(summary);

            document.Add(new Paragraph(" "));

            var table = new PdfPTable(7)
            {
                WidthPercentage = 100,
                SpacingBefore = 10f,
                SpacingAfter = 10f
            };

            float[] columnWidths = { 5f, 20f, 15f, 25f, 10f, 12f, 13f };
            table.SetWidths(columnWidths);

            var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
            AddCell(table, "ID", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Nombre", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Categoría", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Descripción", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Stock", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Fecha Registro", headerFont, BaseColor.DARK_GRAY);
            AddCell(table, "Última Actualización", headerFont, BaseColor.DARK_GRAY);

            var dataFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.BLACK);
            foreach (var articulo in inventario)
            {
                var articuloDict = (IDictionary<string, object>)ToDictionary(articulo);

                // Determinar color de fondo para filas sin stock
                BaseColor backgroundColor = null;
                if (articuloDict.ContainsKey("StockActual") && int.TryParse(articuloDict["StockActual"]?.ToString(), out int stock) && stock <= 0)
                {
                    backgroundColor = new BaseColor(255, 230, 230); // Rojo claro
                }

                AddCell(table, articuloDict.ContainsKey("Id") ? articuloDict["Id"]?.ToString() : "", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("Nombre") ? articuloDict["Nombre"]?.ToString() : "", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("Categoria") ? articuloDict["Categoria"]?.ToString() : "", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("Descripcion") ? TruncateString(articuloDict["Descripcion"]?.ToString(), 60) : "", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("StockActual") ? articuloDict["StockActual"]?.ToString() : "0", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("FechaRegistro") ? FormatDate(articuloDict["FechaRegistro"]?.ToString()) : "", dataFont, backgroundColor);
                AddCell(table, articuloDict.ContainsKey("FechaActualizacion") ? FormatDate(articuloDict["FechaActualizacion"]?.ToString()) : "", dataFont, backgroundColor);
            }

            document.Add(table);
            document.Close();

            stopwatch.Stop();
            _logger.LogInformation("Generación PDF inventario tomó: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return memoryStream.ToArray();
        }

        private void AddCell(PdfPTable table, string text, iTextSharp.text.Font font, BaseColor backgroundColor = null)
        {
            var cell = new PdfPCell(new Phrase(text ?? "", font))
            {
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_MIDDLE,
                Padding = 5
            };

            if (backgroundColor != null)
            {
                cell.BackgroundColor = backgroundColor;
            }
            else
            {
                if (font.IsBold() && font.Color.Equals(BaseColor.WHITE))
                {
                    cell.BackgroundColor = BaseColor.DARK_GRAY;
                }
            }

            table.AddCell(cell);
        }

        // Métodos auxiliares
        private string TruncateString(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
        }

        private string FormatDate(string dateString)
        {
            if (DateTime.TryParse(dateString, out DateTime date))
            {
                return date.ToString("yyyy-MM-dd");
            }
            return dateString ?? "";
        }

        private Dictionary<string, object> ToDictionary(object obj)
        {
            if (obj == null) return new Dictionary<string, object>();

            var dictionary = new Dictionary<string, object>();
            var properties = obj.GetType().GetProperties();

            foreach (var property in properties)
            {
                var value = property.GetValue(obj);
                dictionary[property.Name] = value;
            }

            return dictionary;
        }
    }
}