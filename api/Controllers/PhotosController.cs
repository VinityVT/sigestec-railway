using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using SIGESTEC.API.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SIGESTEC.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PhotosController : ControllerBase
    {
        private readonly IPhotoService _photoService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<PhotosController> _logger;

        public PhotosController(IPhotoService photoService, IWebHostEnvironment environment, ILogger<PhotosController> logger)
        {
            _photoService = photoService;
            _environment = environment;
            _logger = logger;
        }

        [HttpGet("debug-info")]
        public IActionResult GetDebugInfo()
        {
            try
            {
                var currentDirectory = Directory.GetCurrentDirectory();
                var specificPath = @"C:\Users\oomap\source\repos\SistemaTurnosSoporte\SistemaTurnosSoporte";
                var uploadsFolder = Path.Combine(specificPath, "wwwroot", "uploads", "perfiles");

                object filesInUploads;
                if (Directory.Exists(uploadsFolder))
                {
                    filesInUploads = Directory.GetFiles(uploadsFolder)
                        .Select(f => new
                        {
                            FileName = Path.GetFileName(f),
                            CreationTime = System.IO.File.GetCreationTime(f)
                        })
                        .ToList(); // ✅ Convertir a lista explícitamente
                }
                else
                {
                    filesInUploads = new object[0]; // ✅ Array vacío de object
                }

                var debugInfo = new
                {
                    CurrentDirectory = currentDirectory,
                    SpecificPath = specificPath,
                    SpecificPathExists = Directory.Exists(specificPath),
                    UploadsFolder = uploadsFolder,
                    UploadsFolderExists = Directory.Exists(uploadsFolder),
                    FilesInUploads = filesInUploads
                };

                return Ok(debugInfo);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("usuario/{userId}")]
        public async Task<IActionResult> GetUserPhoto(string userId)
        {
            try
            {
                _logger.LogInformation("Solicitando foto para usuario: {UserId}", userId);

                var photoUrl = await _photoService.GetUserPhotoUrlAsync(userId);

                if (string.IsNullOrEmpty(photoUrl))
                {
                    _logger.LogWarning("Foto no encontrada para usuario: {UserId}", userId);
                    return NotFound(new { message = "Foto no encontrada" });
                }

                _logger.LogInformation("Foto encontrada: {PhotoUrl}", photoUrl);
                return Ok(new { photoUrl });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener foto para usuario: {UserId}", userId);
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpGet("servir/{userId}")]
        public IActionResult ServeUserPhoto(string userId)
        {
            try
            {
                _logger.LogInformation("Sirviendo foto para usuario: {UserId}", userId);

                // ✅ RUTA CORREGIDA: Usar la misma lógica que PhotoService
                var specificPath = @"C:\Users\oomap\source\repos\SistemaTurnosSoporte\SistemaTurnosSoporte";
                var uploadsFolder = Path.Combine(specificPath, "wwwroot", "uploads", "perfiles");

                _logger.LogInformation("Buscando en: {UploadsFolder}", uploadsFolder);

                if (!Directory.Exists(uploadsFolder))
                {
                    _logger.LogWarning("Directorio no encontrado: {UploadsFolder}", uploadsFolder);
                    return NotFound("Directorio no encontrado");
                }

                var files = Directory.GetFiles(uploadsFolder, $"{userId}_*");
                _logger.LogInformation("Archivos encontrados: {FileCount}", files.Length);

                if (files.Length > 0)
                {
                    var mostRecentFile = files
                        .Select(f => new FileInfo(f))
                        .OrderByDescending(f => f.CreationTime)
                        .First();

                    var fileName = Path.GetFileName(mostRecentFile.Name);
                    var physicalPath = Path.Combine(uploadsFolder, fileName);

                    _logger.LogInformation("Intentando servir: {PhysicalPath}", physicalPath);

                    if (System.IO.File.Exists(physicalPath))
                    {
                        var fileBytes = System.IO.File.ReadAllBytes(physicalPath);
                        var contentType = GetContentType(physicalPath);
                        _logger.LogInformation("Foto servida exitosamente");
                        return File(fileBytes, contentType);
                    }
                }

                _logger.LogWarning("Foto no encontrada físicamente para usuario: {UserId}", userId);
                return NotFound("Foto no encontrada");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al servir foto para usuario: {UserId}", userId);
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        private string GetContentType(string path)
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                _ => "application/octet-stream"
            };
        }
    }
}