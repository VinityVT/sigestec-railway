using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class ManualUsuarioDTO
    {
        public int Id { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public string TipoContenido { get; set; } = string.Empty;
        public byte[] Contenido { get; set; } = Array.Empty<byte>();
        public long Tamaño { get; set; }
        public DateTime FechaSubida { get; set; }
        public string? UsuarioSubioId { get; set; }
        public string? UsuarioSubioNombre { get; set; }
        public string Version { get; set; } = "1.0";
        public bool Activo { get; set; }
    }

    public class SubirManualDTO
    {
        [Required(ErrorMessage = "El archivo es requerido")]
        public IFormFile Archivo { get; set; } = null!;

        [StringLength(10, ErrorMessage = "La versión no puede exceder 10 caracteres")]
        public string Version { get; set; } = "1.0";
    }

    public class ManualUsuarioInfoDTO
    {
        public int Id { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public string TipoContenido { get; set; } = string.Empty;
        public long Tamaño { get; set; }
        public DateTime FechaSubida { get; set; }
        public string? UsuarioSubioNombre { get; set; }
        public string Version { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public string TamañoFormateado => FormatSize(Tamaño);

        private static string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            int order = 0;
            double len = bytes;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}