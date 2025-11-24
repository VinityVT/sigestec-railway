using AutoMapper;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System;
using System.Linq;

namespace SIGESTEC.API.Helpers
{
    public class AutoMapperProfiles : Profile
    {
        public AutoMapperProfiles()
        {
            // Mapeos de Usuario
            CreateMap<Usuario, UsuarioRespuestaDTO>();

            // Mapeos de Ticket
            CreateMap<Ticket, TicketDTO>()
                .ForMember(dest => dest.UsuarioNombre, opt => opt.MapFrom(src => src.Usuario!.NombreCompleto))
                .ForMember(dest => dest.UsuarioEmail, opt => opt.MapFrom(src => src.Usuario!.Email))
                .ForMember(dest => dest.UsuarioFotoPerfil, opt => opt.MapFrom(src =>
                    ObtenerFotoPerfilUsuario(src.UsuarioId)))
                .ForMember(dest => dest.TecnicoNombre, opt => opt.MapFrom(src =>
                    src.TecnicoAsignado != null ? src.TecnicoAsignado.NombreCompleto : "No asignado"))
                .ForMember(dest => dest.TecnicoEmail, opt => opt.MapFrom(src =>
                    src.TecnicoAsignado != null ? src.TecnicoAsignado.Email : "N/A"))
                .ForMember(dest => dest.TecnicoEspecialidad, opt => opt.MapFrom(src =>
                    src.TecnicoAsignado != null ? src.TecnicoAsignado.Especialidad : "N/A"))
                .ForMember(dest => dest.TecnicoFotoPerfil, opt => opt.MapFrom(src =>
                    src.TecnicoAsignado != null ? ObtenerFotoPerfilUsuario(src.TecnicoId!) : null))
                .ForMember(dest => dest.ComentarioResolucion, opt => opt.MapFrom(src =>
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("resuelto")) != null ?
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("resuelto"))!.Comentario : null))
                .ForMember(dest => dest.TiempoResolucion, opt => opt.MapFrom(src =>
                    src.FechaResolucion.HasValue ? src.FechaResolucion.Value - src.FechaCreacion : (TimeSpan?)null))
                .ForMember(dest => dest.ComentarioCancelacion, opt => opt.MapFrom(src =>
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado")) != null ?
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado"))!.Comentario : null))
                .ForMember(dest => dest.CanceladoPor, opt => opt.MapFrom(src =>
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado")) != null ?
                    src.Historial.FirstOrDefault(h => h.Accion.Contains("cancelado"))!.UsuarioId : null));

            CreateMap<TicketCreacionDTO, Ticket>()
                .ForMember(dest => dest.FechaCreacion, opt => opt.MapFrom(_ => DateTime.UtcNow)) // CORREGIDO: Usar UtcNow
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(_ => "En espera"));

            // Mapeos de Equipo
            CreateMap<Equipo, EquipoDTO>()
                .ForMember(dest => dest.Componentes, opt => opt.MapFrom(src => src.Componentes))
                .ForMember(dest => dest.HistorialIncidentes, opt => opt.MapFrom(src => src.HistorialIncidentes));

            CreateMap<EquipoCreacionDTO, Equipo>()
                .ForMember(dest => dest.Componentes, opt => opt.MapFrom(src => src.Componentes))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Estado) ? "Disponible" : src.Estado));

            // Mapeos de Componente
            CreateMap<Componente, ComponenteDTO>()
                .ForMember(dest => dest.EquipoNumeroSerie, opt => opt.MapFrom(src => src.Equipo!.NumeroSerie))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Estado) ? "Operativo" : src.Estado));

            CreateMap<ComponenteCreacionDTO, Componente>()
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Estado) ? "Operativo" : src.Estado));

            // Mapeos de HistorialIncidente
            CreateMap<HistorialIncidente, HistorialIncidenteDTO>()
                .ForMember(dest => dest.EquipoNumeroSerie, opt => opt.MapFrom(src => src.Equipo!.NumeroSerie))
                .ForMember(dest => dest.Revisado, opt => opt.MapFrom(src => src.Revisado))
                .ForMember(dest => dest.FechaRevision, opt => opt.MapFrom(src => src.FechaRevision))
                .ForMember(dest => dest.RevisadoPor, opt => opt.MapFrom(src => src.RevisadoPor))
                .ForMember(dest => dest.ComentarioRevision, opt => opt.MapFrom(src => src.ComentarioRevision))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Estado) ? "Reportado" : src.Estado))
                .ForMember(dest => dest.Prioridad, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Prioridad) ? "Media" : src.Prioridad));

            CreateMap<HistorialIncidenteCreacionDTO, HistorialIncidente>()
                .ForMember(dest => dest.Fecha, opt => opt.MapFrom(_ => DateTime.Now))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Estado) ? "Reportado" : src.Estado))
                .ForMember(dest => dest.Prioridad, opt => opt.MapFrom(src =>
                    string.IsNullOrEmpty(src.Prioridad) ? "Media" : src.Prioridad))
                .ForMember(dest => dest.Revisado, opt => opt.MapFrom(_ => false))
                .ForMember(dest => dest.FechaRevision, opt => opt.MapFrom(_ => (DateTime?)null))
                .ForMember(dest => dest.RevisadoPor, opt => opt.MapFrom(_ => (string?)null))
                .ForMember(dest => dest.ComentarioRevision, opt => opt.MapFrom(_ => (string?)null));
        }

        // Método auxiliar para obtener la foto de perfil - ACTUALIZADO
        private static string? ObtenerFotoPerfilUsuario(string usuarioId)
        {
            try
            {
                if (string.IsNullOrEmpty(usuarioId))
                    return null;

                // Usar el endpoint de la API para servir fotos
                return $"/api/photos/servir/{usuarioId}";
            }
            catch (Exception ex)
            {
                // Log the error but don't throw to avoid breaking the mapping
                System.Diagnostics.Debug.WriteLine($"Error obteniendo foto de perfil para {usuarioId}: {ex.Message}");
                return null;
            }
        }
    }
}