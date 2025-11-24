using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;

namespace SIGESTEC.API.Entities
{
    public class Usuario : IdentityUser
    {
        public string NombreCompleto { get; set; } = null!;
        public bool EsTecnico { get; set; }
        public string? Especialidad { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}