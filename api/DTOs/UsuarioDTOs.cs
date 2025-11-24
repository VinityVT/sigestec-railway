using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    // DTO NUEVO: Para el perfil del usuario
    public class UsuarioPerfilDTO
    {
        public string Id { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EsTecnico { get; set; }
        public bool EmailConfirmado { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public DateTime FechaCreacion { get; set; }
        public string? Telefono { get; set; }
        public string? Especialidad { get; set; }
    }

    public class UsuarioLoginDTO
    {
        [Required]
        [EmailAddress]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }
    }

    public class UsuarioRegistroDTO
    {
        [Required]
        [EmailAddress]
        public required string Email { get; set; }

        [Required]
        public required string NombreCompleto { get; set; }

        [Required]
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        public required string Password { get; set; }

        public bool EsTecnico { get; set; } = false;
    }

    public class UsuarioRespuestaDTO
    {
        public required string Id { get; set; }
        public required string NombreCompleto { get; set; }
        public required string Email { get; set; }
        public required bool EsTecnico { get; set; }
        public required string Token { get; set; }
    }

    public class UsuarioActualizacionDTO
    {
        public string? NombreCompleto { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Especialidad { get; set; }
    }

    public class EmpleadoRegistroDTO
    {
        [Required]
        [EmailAddress]
        public required string Email { get; set; }

        [Required]
        public required string NombreCompleto { get; set; }

        [Required]
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        public required string Password { get; set; }

        public string? Telefono { get; set; }
        public string? Departamento { get; set; }
        public string? Posicion { get; set; }
    }

    public class UsuarioInfoDTO
    {
        public required string Id { get; set; }
        public required string NombreCompleto { get; set; }
        public required string Email { get; set; }
        public required bool EsTecnico { get; set; }
        public required bool EmailConfirmado { get; set; }
        public required bool Bloqueado { get; set; }
        public required List<string> Roles { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public class BloquearUsuarioDTO
    {
        public required bool Bloquear { get; set; }
    }

    public class ReiniciarPasswordDTO
    {
        [Required(ErrorMessage = "La nueva contraseña es requerida")]
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        public required string NuevaPassword { get; set; }
    }

    public class EmpleadoRespuestaDTO
    {
        public required int Id { get; set; }
        public required string NombreCompleto { get; set; }
        public required string Email { get; set; }
        public string? Telefono { get; set; }
        public string? Departamento { get; set; }
        public string? Posicion { get; set; }
        public required DateTime FechaContratacion { get; set; }
    }

    public class UsuarioDetalleDTO
    {
        public string Id { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EsTecnico { get; set; }
        public bool EmailConfirmado { get; set; }
        public bool Bloqueado { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public DateTime FechaCreacion { get; set; }
        public string? Telefono { get; set; }
        public string? Especialidad { get; set; }
        public DateTimeOffset? UltimoAcceso { get; set; }
    }

    public class UsuarioEdicionDTO
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es requerido")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres")]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El email es requerido")]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "El formato del teléfono no es válido")]
        public string? Telefono { get; set; }

        [StringLength(100, ErrorMessage = "La especialidad no puede exceder 100 caracteres")]
        public string? Especialidad { get; set; }

        public bool EsTecnico { get; set; }

        [Required(ErrorMessage = "Debe asignar al menos un rol")]
        public List<string> Roles { get; set; } = new List<string>();
    }
}