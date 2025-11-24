using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public interface IPhotoService
    {
        Task<string?> GetUserPhotoUrlAsync(string userId);
    }

    public class PhotoService : IPhotoService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<PhotoService> _logger;

        public PhotoService(IWebHostEnvironment environment, ILogger<PhotoService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<string?> GetUserPhotoUrlAsync(string userId)
        {
            try
            {
                if (string.IsNullOrEmpty(userId))
                    return null;

                // ✅ RUTA CORREGIDA: Apuntar directamente a SistemaTurnosSoporte
                var webProjectPath = GetWebProjectPath();
                var uploadsFolder = Path.Combine(webProjectPath, "wwwroot", "uploads", "perfiles");

                _logger.LogInformation("Buscando fotos en: {UploadsFolder}", uploadsFolder);

                if (!Directory.Exists(uploadsFolder))
                {
                    _logger.LogWarning("El directorio de uploads no existe: {UploadsFolder}", uploadsFolder);
                    return null;
                }

                var files = Directory.GetFiles(uploadsFolder, $"{userId}_*");
                _logger.LogInformation("Archivos encontrados para {UserId}: {FileCount}", userId, files.Length);

                if (files.Length > 0)
                {
                    var mostRecentFile = files
                        .Select(f => new FileInfo(f))
                        .OrderByDescending(f => f.CreationTime)
                        .First();

                    var fileName = Path.GetFileName(mostRecentFile.Name);
                    // ✅ URL CORRECTA para acceder desde el frontend
                    var photoUrl = $"/uploads/perfiles/{fileName}";

                    _logger.LogInformation("Foto encontrada: {PhotoUrl}", photoUrl);
                    return photoUrl;
                }

                _logger.LogInformation("No se encontraron fotos para el usuario: {UserId}", userId);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo foto de perfil para {UserId}", userId);
                return null;
            }
        }

        private string GetWebProjectPath()
        {
            try
            {
                var currentDirectory = Directory.GetCurrentDirectory();
                _logger.LogInformation("Directorio actual de la API: {CurrentDirectory}", currentDirectory);

                // ✅ RUTA ESPECÍFICA para tu proyecto SistemaTurnosSoporte
                var specificPath = @"C:\Users\oomap\source\repos\SistemaTurnosSoporte\SistemaTurnosSoporte";

                _logger.LogInformation("Verificando ruta específica: {Path}", specificPath);
                if (Directory.Exists(specificPath))
                {
                    var wwwrootPath = Path.Combine(specificPath, "wwwroot");
                    if (Directory.Exists(wwwrootPath))
                    {
                        _logger.LogInformation("Proyecto Web encontrado en ruta específica: {Path}", specificPath);
                        return specificPath;
                    }
                }

                // Rutas alternativas por si la específica falla
                var possiblePaths = new[]
                {
                    Path.Combine(currentDirectory, "..", "..", "..", "..", "SistemaTurnosSoporte"),
                    Path.Combine(currentDirectory, "..", "..", "..", "SistemaTurnosSoporte"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                               "source", "repos", "SistemaTurnosSoporte", "SistemaTurnosSoporte")
                };

                foreach (var path in possiblePaths)
                {
                    _logger.LogInformation("Verificando ruta alternativa: {Path}", path);
                    if (Directory.Exists(path))
                    {
                        var wwwrootPath = Path.Combine(path, "wwwroot");
                        if (Directory.Exists(wwwrootPath))
                        {
                            _logger.LogInformation("Proyecto Web encontrado en: {Path}", path);
                            return path;
                        }
                    }
                }

                _logger.LogWarning("No se encontró el proyecto Web, usando directorio actual");
                return currentDirectory;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al buscar el proyecto Web");
                return Directory.GetCurrentDirectory();
            }
        }
    }
}