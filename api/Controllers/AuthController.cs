using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using SIGESTEC.API.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SigestecApi.Controllers
{
    [ApiController]
    [Route("api/Auth")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;
        private readonly UserManager<Usuario> _userManager;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            AuthService authService,
            UserManager<Usuario> userManager,
            IMemoryCache memoryCache,
            ILogger<AuthController> logger)
        {
            _authService = authService;
            _userManager = userManager;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        // ENDPOINT NUEVO: Obtener perfil del usuario autenticado
        [HttpGet("perfil")]
        [Authorize]
        public async Task<ActionResult<UsuarioPerfilDTO>> ObtenerPerfilUsuario()
        {
            try
            {
                // Obtener el ID del usuario desde el token
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { message = "Usuario no autenticado" });
                }

                var usuario = await _userManager.Users
                    .Where(u => u.Id == userId)
                    .Select(u => new UsuarioPerfilDTO
                    {
                        Id = u.Id,
                        NombreCompleto = u.NombreCompleto ?? "Sin nombre",
                        Email = u.Email ?? "Sin email",
                        EsTecnico = u.EsTecnico,
                        EmailConfirmado = u.EmailConfirmed,
                        Telefono = u.PhoneNumber ?? "No especificado",
                        Especialidad = u.Especialidad ?? "No especificada",
                        FechaCreacion = u.FechaCreacion,
                        Roles = new List<string>() // Inicializar la lista
                    })
                    .FirstOrDefaultAsync();

                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                // Obtener roles del usuario y asignarlos
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    usuario.Roles = roles.ToList();
                }

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener perfil del usuario");
                return StatusCode(500, new
                {
                    message = "Error interno del servidor al obtener el perfil",
                    error = ex.Message
                });
            }
        }

        [HttpPost("registro-empleado")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<EmpleadoRespuestaDTO>> RegistrarEmpleado(EmpleadoRegistroDTO modelo)
        {
            try
            {
                var resultado = await _authService.RegistrarEmpleado(modelo);
                _memoryCache.Remove("usuarios_cache");
                return Ok(resultado);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("empleados")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<EmpleadoRespuestaDTO>>> ObtenerTodosEmpleados()
        {
            var empleados = await _authService.ObtenerTodosEmpleados();
            return Ok(empleados);
        }

        [HttpGet("usuarios")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<UsuarioInfoDTO>>> ObtenerTodosUsuarios()
        {
            try
            {
                _memoryCache.Remove("usuarios_cache");
                List<UsuarioInfoDTO> usuarios;

                // ORDENAR POR FECHA DE CREACIÓN DESCENDENTE (MÁS RECIENTES PRIMERO)
                var usersFromDb = await _userManager.Users
                    .OrderByDescending(u => u.FechaCreacion) // ORDEN CRÍTICO - MÁS RECIENTES PRIMERO
                    .ToListAsync();

                usuarios = new List<UsuarioInfoDTO>();

                foreach (var user in usersFromDb)
                {
                    var roles = await _userManager.GetRolesAsync(user);

                    usuarios.Add(new UsuarioInfoDTO
                    {
                        Id = user.Id,
                        NombreCompleto = user.NombreCompleto ?? "Sin nombre",
                        Email = user.Email ?? "Sin email",
                        EsTecnico = user.EsTecnico,
                        EmailConfirmado = user.EmailConfirmed,
                        Bloqueado = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.Now,
                        Roles = roles.ToList(),
                        FechaCreacion = user.FechaCreacion // INCLUIR FECHA DE CREACIÓN
                    });
                }

                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetSlidingExpiration(TimeSpan.FromSeconds(30))
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(1));

                _memoryCache.Set("usuarios_cache", usuarios, cacheOptions);

                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error interno del servidor al obtener usuarios",
                    error = ex.Message
                });
            }
        }

        [HttpPost("registro")]
        [AllowAnonymous]
        public async Task<ActionResult<UsuarioRespuestaDTO>> Registro(UsuarioRegistroDTO modelo)
        {
            var resultado = await _authService.RegistrarUsuario(modelo);
            _memoryCache.Remove("usuarios_cache");
            return Ok(resultado);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<UsuarioRespuestaDTO>> Login(UsuarioLoginDTO modelo)
        {
            var resultado = await _authService.Login(modelo);
            return Ok(new
            {
                resultado.Id,
                resultado.NombreCompleto,
                resultado.Email,
                resultado.EsTecnico,
                resultado.Token,
                Roles = new List<string> { resultado.EsTecnico ? "Tecnico" : "Usuario" }
            });
        }

        [HttpPut("tecnicos/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioRespuestaDTO>> ActualizarTecnico(string id, UsuarioActualizacionDTO modelo)
        {
            try
            {
                var tecnicoActualizado = await _authService.ActualizarTecnico(id, modelo);
                _memoryCache.Remove("usuarios_cache");
                return Ok(tecnicoActualizado);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error interno al actualizar técnico", details = ex.Message });
            }
        }

        [HttpGet("tecnicos/{id}")]
        [Authorize(Roles = "Admin,Tecnico")]
        public async Task<ActionResult<UsuarioRespuestaDTO>> ObtenerTecnicoPorId(string id)
        {
            var tecnico = await _authService.ObtenerTecnicoPorId(id);
            if (tecnico == null)
            {
                return NotFound(new { message = "Técnico no encontrado" });
            }
            return Ok(tecnico);
        }

        [HttpDelete("usuarios/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EliminarUsuario(string id)
        {
            try
            {
                var usuario = await _userManager.FindByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Usuario no encontrado"
                    });
                }

                if (await _userManager.IsInRoleAsync(usuario, "Admin"))
                {
                    var admins = await _userManager.GetUsersInRoleAsync("Admin");
                    if (admins.Count <= 1)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "No se puede eliminar el único administrador del sistema"
                        });
                    }
                }

                var resultado = await _userManager.DeleteAsync(usuario);
                if (!resultado.Succeeded)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Error al eliminar usuario",
                        errors = resultado.Errors
                    });
                }

                _memoryCache.Remove("usuarios_cache");

                return Ok(new
                {
                    success = true,
                    message = "Usuario eliminado correctamente"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno al eliminar usuario",
                    error = ex.Message
                });
            }
        }

        [HttpPost("usuarios/{id}/bloquear")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BloquearUsuario(string id, [FromBody] BloquearUsuarioDTO modelo)
        {
            try
            {
                var usuario = await _userManager.FindByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                var resultado = await _userManager.SetLockoutEndDateAsync(usuario,
                    modelo.Bloquear ? DateTimeOffset.Now.AddYears(100) : null);

                if (!resultado.Succeeded)
                {
                    return BadRequest(new { message = "Error al bloquear/desbloquear usuario", errors = resultado.Errors });
                }

                _memoryCache.Remove("usuarios_cache");
                return Ok(new
                {
                    success = true,
                    message = modelo.Bloquear ? "Usuario bloqueado correctamente" : "Usuario desbloqueado correctamente"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno al bloquear usuario",
                    error = ex.Message
                });
            }
        }

        [HttpPost("usuarios/{id}/reiniciar-password")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ReiniciarPassword(string id, [FromBody] ReiniciarPasswordDTO modelo)
        {
            try
            {
                var usuario = await _userManager.FindByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
                var resultado = await _userManager.ResetPasswordAsync(usuario, token, modelo.NuevaPassword);

                if (!resultado.Succeeded)
                {
                    return BadRequest(new { message = "Error al reiniciar contraseña", errors = resultado.Errors });
                }

                return Ok(new { message = "Contraseña reiniciada correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error interno al reiniciar contraseña", error = ex.Message });
            }
        }

        [HttpGet("usuarios/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDetalleDTO>> ObtenerUsuarioPorId(string id)
        {
            try
            {
                var usuario = await _userManager.Users
                    .Where(u => u.Id == id)
                    .Select(u => new UsuarioDetalleDTO
                    {
                        Id = u.Id,
                        NombreCompleto = u.NombreCompleto ?? "Sin nombre",
                        Email = u.Email ?? "Sin email",
                        EsTecnico = u.EsTecnico,
                        EmailConfirmado = u.EmailConfirmed,
                        Bloqueado = u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.Now,
                        Telefono = u.PhoneNumber ?? "No especificado",
                        FechaCreacion = u.FechaCreacion,
                        Especialidad = u.Especialidad ?? "No especificada",
                        UltimoAcceso = u.LockoutEnd
                    })
                    .FirstOrDefaultAsync();

                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                // Obtener roles del usuario
                var user = await _userManager.FindByIdAsync(id);
                if (user != null)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    usuario.Roles = roles.ToList();
                }

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener usuario por ID: {UserId}", id);
                return StatusCode(500, new
                {
                    message = "Error interno del servidor al obtener el usuario",
                    error = ex.Message
                });
            }
        }

        [HttpGet("usuarios/{id}/editar")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioEdicionDTO>> ObtenerUsuarioParaEditar(string id)
        {
            try
            {
                var usuario = await _userManager.FindByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                var roles = await _userManager.GetRolesAsync(usuario);

                var usuarioEdicion = new UsuarioEdicionDTO
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto ?? string.Empty,
                    Email = usuario.Email ?? string.Empty,
                    Telefono = usuario.PhoneNumber ?? string.Empty,
                    Especialidad = usuario.Especialidad ?? string.Empty,
                    EsTecnico = usuario.EsTecnico,
                    Roles = roles.ToList()
                };

                return Ok(usuarioEdicion);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener usuario para editar: {UserId}", id);
                return StatusCode(500, new { message = "Error interno al obtener el usuario", error = ex.Message });
            }
        }

        [HttpPut("usuarios/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioRespuestaDTO>> ActualizarUsuario(string id, [FromBody] UsuarioEdicionDTO modelo)
        {
            try
            {
                var usuario = await _userManager.FindByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                // Actualizar propiedades básicas
                usuario.NombreCompleto = modelo.NombreCompleto ?? usuario.NombreCompleto;
                usuario.Email = modelo.Email ?? usuario.Email;
                usuario.UserName = modelo.Email ?? usuario.UserName;
                usuario.PhoneNumber = modelo.Telefono;
                usuario.Especialidad = modelo.Especialidad;
                usuario.EsTecnico = modelo.EsTecnico;

                var resultadoActualizacion = await _userManager.UpdateAsync(usuario);
                if (!resultadoActualizacion.Succeeded)
                {
                    return BadRequest(new
                    {
                        message = "Error al actualizar el usuario",
                        errors = resultadoActualizacion.Errors
                    });
                }

                // Actualizar roles si es necesario
                var rolesActuales = await _userManager.GetRolesAsync(usuario);
                var resultadoRemoverRoles = await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);

                if (!resultadoRemoverRoles.Succeeded)
                {
                    return BadRequest(new
                    {
                        message = "Error al actualizar roles",
                        errors = resultadoRemoverRoles.Errors
                    });
                }

                // Determinar el rol principal basado en EsTecnico y los roles seleccionados
                var rolPrincipal = modelo.EsTecnico ? "Tecnico" : "Usuario";
                if (modelo.Roles.Contains("Admin"))
                {
                    rolPrincipal = "Admin";
                }

                var rolesAAgregar = new List<string> { rolPrincipal };

                // Si es técnico y admin, agregar ambos roles
                if (modelo.EsTecnico && rolPrincipal == "Admin")
                {
                    rolesAAgregar.Add("Tecnico");
                }

                var resultadoAgregarRoles = await _userManager.AddToRolesAsync(usuario, rolesAAgregar);

                if (!resultadoAgregarRoles.Succeeded)
                {
                    return BadRequest(new
                    {
                        message = "Error al asignar roles",
                        errors = resultadoAgregarRoles.Errors
                    });
                }

                return Ok(new UsuarioRespuestaDTO
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto ?? string.Empty,
                    Email = usuario.Email ?? string.Empty,
                    EsTecnico = usuario.EsTecnico,
                    Token = string.Empty // No generar nuevo token para edición
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar usuario: {UserId}", id);
                return StatusCode(500, new { message = "Error interno al actualizar el usuario", error = ex.Message });
            }
        }
    }
}