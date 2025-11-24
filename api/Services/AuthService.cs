using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SIGESTEC.API.Services
{
    public class AuthService
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public AuthService(
            UserManager<Usuario> userManager,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _configuration = configuration;
            _context = context;
        }

        public async Task<UsuarioRespuestaDTO> RegistrarUsuario(UsuarioRegistroDTO modelo)
        {
            var usuario = new Usuario
            {
                UserName = modelo.Email,
                Email = modelo.Email,
                NombreCompleto = modelo.NombreCompleto,
                EsTecnico = modelo.EsTecnico,
                FechaCreacion = DateTime.UtcNow // FECHA ACTUAL
            };

            var resultado = await _userManager.CreateAsync(usuario, modelo.Password);

            if (resultado.Succeeded)
            {
                var role = modelo.EsTecnico ? "Tecnico" : "Usuario";
                await _userManager.AddToRoleAsync(usuario, role);

                var token = await GenerarToken(usuario);
                if (token == null)
                {
                    throw new ApplicationException("Error al generar el token");
                }

                return new UsuarioRespuestaDTO
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto,
                    Email = usuario.Email,
                    EsTecnico = usuario.EsTecnico,
                    Token = token
                };
            }

            throw new ApplicationException("Error al crear el usuario: " + string.Join(", ", resultado.Errors));
        }

        public async Task<UsuarioRespuestaDTO?> ObtenerTecnicoPorId(string id)
        {
            var usuario = await _userManager.Users
                .Where(u => u.Id == id && u.EsTecnico)
                .Select(u => new UsuarioRespuestaDTO
                {
                    Id = u.Id,
                    NombreCompleto = u.NombreCompleto ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    EsTecnico = u.EsTecnico,
                    Token = string.Empty
                })
                .FirstOrDefaultAsync();

            return usuario;
        }

        public async Task<UsuarioRespuestaDTO> ActualizarTecnico(string id, UsuarioActualizacionDTO modelo)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null || !usuario.EsTecnico)
            {
                throw new KeyNotFoundException("Técnico no encontrado");
            }

            usuario.NombreCompleto = modelo.NombreCompleto ?? usuario.NombreCompleto ?? string.Empty;
            usuario.Email = modelo.Email ?? usuario.Email ?? string.Empty;
            usuario.UserName = modelo.Email ?? usuario.UserName ?? string.Empty;

            var resultado = await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                throw new ApplicationException($"Error al actualizar técnico: {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
            }

            return new UsuarioRespuestaDTO
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto ?? string.Empty,
                Email = usuario.Email ?? string.Empty,
                EsTecnico = usuario.EsTecnico,
                Token = string.Empty
            };
        }

        public async Task<UsuarioRespuestaDTO> Login(UsuarioLoginDTO modelo)
        {
            var usuario = await _userManager.FindByEmailAsync(modelo.Email);

            if (usuario == null || !await _userManager.CheckPasswordAsync(usuario, modelo.Password))
            {
                throw new ApplicationException("Credenciales inválidas");
            }

            var isLockedOut = await _userManager.IsLockedOutAsync(usuario);
            if (isLockedOut)
            {
                throw new ApplicationException("Usuario bloqueado. Contacte al administrador.");
            }

            var token = await GenerarToken(usuario);
            if (token == null)
            {
                throw new ApplicationException("Error al generar el token");
            }

            return new UsuarioRespuestaDTO
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto ?? string.Empty,
                Email = usuario.Email ?? string.Empty,
                EsTecnico = usuario.EsTecnico,
                Token = token
            };
        }

        public async Task<EmpleadoRespuestaDTO> RegistrarEmpleado(EmpleadoRegistroDTO modelo)
        {
            var usuario = new Usuario
            {
                UserName = modelo.Email,
                Email = modelo.Email,
                NombreCompleto = modelo.NombreCompleto,
                EsTecnico = false,
                Especialidad = "N/A",
                FechaCreacion = DateTime.UtcNow // FECHA ACTUAL
            };

            var resultado = await _userManager.CreateAsync(usuario, modelo.Password);

            if (!resultado.Succeeded)
            {
                throw new ApplicationException("Error al crear el usuario: " + string.Join(", ", resultado.Errors));
            }

            await _userManager.AddToRoleAsync(usuario, "Empleado");

            var empleado = new Empleado
            {
                NombreCompleto = modelo.NombreCompleto,
                Email = modelo.Email,
                Telefono = modelo.Telefono ?? string.Empty,
                Departamento = modelo.Departamento ?? string.Empty,
                Posicion = modelo.Posicion ?? string.Empty,
                FechaContratacion = DateTime.UtcNow
            };

            _context.Empleados.Add(empleado);
            await _context.SaveChangesAsync();

            return new EmpleadoRespuestaDTO
            {
                Id = empleado.Id,
                NombreCompleto = empleado.NombreCompleto,
                Email = empleado.Email,
                Telefono = empleado.Telefono,
                Departamento = empleado.Departamento,
                Posicion = empleado.Posicion,
                FechaContratacion = empleado.FechaContratacion
            };
        }

        public async Task<List<EmpleadoRespuestaDTO>> ObtenerTodosEmpleados()
        {
            var empleados = await _context.Empleados
                .Select(e => new EmpleadoRespuestaDTO
                {
                    Id = e.Id,
                    NombreCompleto = e.NombreCompleto,
                    Email = e.Email,
                    Telefono = e.Telefono ?? string.Empty,
                    Departamento = e.Departamento ?? string.Empty,
                    Posicion = e.Posicion ?? string.Empty,
                    FechaContratacion = e.FechaContratacion
                })
                .ToListAsync();

            return empleados;
        }

        private async Task<string?> GenerarToken(Usuario usuario)
        {
            var roles = await _userManager.GetRolesAsync(usuario);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id),
                new Claim(ClaimTypes.Email, usuario.Email ?? string.Empty),
                new Claim(ClaimTypes.Name, usuario.NombreCompleto ?? string.Empty),
                new Claim("EsTecnico", usuario.EsTecnico.ToString())
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key no configurada")));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiracion = DateTime.Now.AddHours(12);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expiracion,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}