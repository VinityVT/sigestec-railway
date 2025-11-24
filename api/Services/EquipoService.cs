using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SIGESTEC.API.Data;
using SIGESTEC.API.DTOs;
using SIGESTEC.API.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace SIGESTEC.API.Services
{
    public class EquipoService : IEquipoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<EquipoService> _logger;

        public EquipoService(
            ApplicationDbContext context,
            IMapper mapper,
            ILogger<EquipoService> logger)
        {
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<List<EquipoDTO>> ObtenerTodos()
        {
            var equipos = await _context.Equipos
                .Include(e => e.Componentes)
                .Include(e => e.HistorialIncidentes)
                .OrderBy(e => e.Estado)
                .ThenBy(e => e.Tipo)
                .ToListAsync();

            return _mapper.Map<List<EquipoDTO>>(equipos);
        }

        public async Task<List<EquipoDTO>> ObtenerEquiposDisponibles()
        {
            var equipos = await _context.Equipos
                .Include(e => e.Componentes)
                .Where(e => e.Estado == "Disponible")
                .OrderBy(e => e.Tipo)
                .ToListAsync();

            return _mapper.Map<List<EquipoDTO>>(equipos);
        }

        public async Task<List<EquipoDTO>> ObtenerEquiposPorEstado(string estado)
        {
            var equipos = await _context.Equipos
                .Include(e => e.Componentes)
                .Where(e => e.Estado == estado)
                .OrderBy(e => e.Tipo)
                .ToListAsync();

            return _mapper.Map<List<EquipoDTO>>(equipos);
        }

        public async Task<EquipoDTO?> ObtenerPorId(int id)
        {
            var equipo = await _context.Equipos
                .Include(e => e.Componentes)
                .Include(e => e.HistorialIncidentes)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipo == null) return null;

            return _mapper.Map<EquipoDTO>(equipo);
        }

        public async Task<EquipoDTO> CrearEquipo(EquipoCreacionDTO modelo)
        {
            if (await _context.Equipos.AnyAsync(e => e.NumeroSerie == modelo.NumeroSerie))
            {
                throw new InvalidOperationException("Ya existe un equipo con este número de serie.");
            }

            var equipo = _mapper.Map<Equipo>(modelo);

            try
            {
                _context.Equipos.Add(equipo);
                await _context.SaveChangesAsync();

                var equipoCreado = await _context.Equipos
                    .Include(e => e.Componentes)
                    .Include(e => e.HistorialIncidentes)
                    .FirstOrDefaultAsync(e => e.Id == equipo.Id);

                return _mapper.Map<EquipoDTO>(equipoCreado);
            }
            catch (DbUpdateException ex)
            {
                throw new ApplicationException($"Error al guardar el equipo: {ex.InnerException?.Message ?? ex.Message}");
            }
            catch (Exception ex)
            {
                throw new ApplicationException($"Error inesperado al crear el equipo: {ex.Message}");
            }
        }

        public async Task<bool> ActualizarEquipo(int id, EquipoCreacionDTO modelo)
        {
            var equipo = await _context.Equipos
                .Include(e => e.Componentes)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipo == null) return false;

            if (await _context.Equipos.AnyAsync(e => e.NumeroSerie == modelo.NumeroSerie && e.Id != id))
            {
                throw new InvalidOperationException("Ya existe otro equipo con este número de serie.");
            }

            equipo.NumeroSerie = modelo.NumeroSerie;
            equipo.Modelo = modelo.Modelo;
            equipo.Marca = modelo.Marca;
            equipo.Tipo = modelo.Tipo;
            equipo.FechaAdquisicion = modelo.FechaAdquisicion;
            equipo.Descripcion = modelo.Descripcion;
            equipo.Estado = modelo.Estado;

            var componentesExistentesIds = equipo.Componentes.Select(c => c.Id).ToList();
            var componentesDtoIds = modelo.Componentes
                .Where(c => c.Id.HasValue && c.Id > 0)
                .Select(c => c.Id.Value)
                .ToList();
            var componentesAEliminar = equipo.Componentes
                .Where(c => !componentesDtoIds.Contains(c.Id))
                .ToList();

            foreach (var componente in componentesAEliminar)
            {
                _context.Componentes.Remove(componente);
            }
            foreach (var componenteDto in modelo.Componentes)
            {
                if (componenteDto.Id.HasValue && componenteDto.Id > 0)
                {
                    var componenteExistente = equipo.Componentes
                        .FirstOrDefault(c => c.Id == componenteDto.Id.Value);

                    if (componenteExistente != null)
                    {
                        componenteExistente.Nombre = componenteDto.Nombre ?? "";
                        componenteExistente.NumeroSerie = componenteDto.NumeroSerie;
                        componenteExistente.Modelo = componenteDto.Modelo;
                        componenteExistente.Marca = componenteDto.Marca;
                        componenteExistente.Especificaciones = componenteDto.Especificaciones;
                        componenteExistente.Estado = componenteDto.Estado ?? "Operativo";
                    }
                }
                else
                {
                    var nuevoComponente = new Componente
                    {
                        Nombre = componenteDto.Nombre ?? "",
                        NumeroSerie = componenteDto.NumeroSerie,
                        Modelo = componenteDto.Modelo,
                        Marca = componenteDto.Marca,
                        Especificaciones = componenteDto.Especificaciones,
                        Estado = componenteDto.Estado ?? "Operativo",
                        EquipoId = id
                    };

                    _context.Componentes.Add(nuevoComponente);
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CambiarEstadoEquipo(int id, string estado)
        {
            var equipo = await _context.Equipos.FindAsync(id);
            if (equipo == null) return false;

            equipo.Estado = estado;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EliminarEquipo(int id)
        {
            var equipo = await _context.Equipos
                .Include(e => e.Componentes)
                .Include(e => e.HistorialIncidentes)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipo == null) return false;

            _context.Componentes.RemoveRange(equipo.Componentes);

            _context.HistorialIncidentes.RemoveRange(equipo.HistorialIncidentes);

            _context.Equipos.Remove(equipo);

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<HistorialIncidenteDTO>> ObtenerHistorialPorEquipo(int equipoId)
        {
            var historial = await _context.HistorialIncidentes
                .Where(h => h.EquipoId == equipoId)
                .OrderByDescending(h => h.Fecha)
                .ToListAsync();

            return _mapper.Map<List<HistorialIncidenteDTO>>(historial);
        }

        public async Task<List<HistorialIncidenteDTO>> ObtenerHistorialPorEstado(string estado)
        {
            var historial = await _context.HistorialIncidentes
                .Where(h => h.Estado == estado)
                .OrderByDescending(h => h.Fecha)
                .ToListAsync();

            return _mapper.Map<List<HistorialIncidenteDTO>>(historial);
        }

        public async Task<HistorialIncidenteDTO?> AgregarIncidente(int equipoId, HistorialIncidenteCreacionDTO incidenteDto)
        {
            try
            {
                _logger.LogInformation("Agregando incidente al equipo {EquipoId}", equipoId);

                var equipo = await _context.Equipos.FindAsync(equipoId);
                if (equipo == null)
                {
                    _logger.LogWarning("Equipo {EquipoId} no encontrado", equipoId);
                    return null;
                }

                // Validar que el incidenteDto no sea nulo
                if (incidenteDto == null)
                {
                    throw new ArgumentNullException(nameof(incidenteDto), "El DTO de incidente no puede ser nulo");
                }

                var incidente = _mapper.Map<HistorialIncidente>(incidenteDto);
                incidente.EquipoId = equipoId;
                incidente.Fecha = DateTime.UtcNow;

                // Asegurar valores por defecto si son nulos
                incidente.Estado = incidente.Estado ?? "Reportado";
                incidente.Prioridad = incidente.Prioridad ?? "Media";

                _context.HistorialIncidentes.Add(incidente);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Incidente {IncidenteId} agregado exitosamente al equipo {EquipoId}", incidente.Id, equipoId);

                // Cargar el incidente con datos relacionados para el DTO
                var incidenteConRelaciones = await _context.HistorialIncidentes
                    .Include(h => h.Equipo)
                    .FirstOrDefaultAsync(h => h.Id == incidente.Id);

                return _mapper.Map<HistorialIncidenteDTO>(incidenteConRelaciones);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al agregar incidente al equipo {EquipoId}", equipoId);
                throw;
            }
        }

        public async Task<bool> ActualizarIncidente(int incidenteId, HistorialIncidenteCreacionDTO incidenteDto)
        {
            var incidente = await _context.HistorialIncidentes.FindAsync(incidenteId);
            if (incidente == null) return false;

            _mapper.Map(incidenteDto, incidente);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<ComponenteDTO?> ObtenerComponentePorId(int componenteId)
        {
            var componente = await _context.Componentes
                .Include(c => c.Equipo)
                .FirstOrDefaultAsync(c => c.Id == componenteId);

            if (componente == null) return null;

            return _mapper.Map<ComponenteDTO>(componente);
        }

        public async Task<bool> ActualizarComponente(int componenteId, ComponenteCreacionDTO modelo)
        {
            var componente = await _context.Componentes.FindAsync(componenteId);
            if (componente == null) return false;

            _mapper.Map(modelo, componente);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> CambiarEstadoComponente(int componenteId, string estado)
        {
            var componente = await _context.Componentes.FindAsync(componenteId);
            if (componente == null) return false;

            componente.Estado = estado;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<EquipoReporteDTO> GenerarReporteInventario()
        {
            var reporte = new EquipoReporteDTO
            {
                TotalEquipos = await _context.Equipos.CountAsync(),
                EquiposDisponibles = await _context.Equipos.CountAsync(e => e.Estado == "Disponible"),
                EquiposEnUso = await _context.Equipos.CountAsync(e => e.Estado == "EnUso"),
                EquiposEnMantenimiento = await _context.Equipos.CountAsync(e => e.Estado == "EnMantenimiento"),
                EquiposDadosDeBaja = await _context.Equipos.CountAsync(e => e.Estado == "DadoDeBaja"),
                UltimosEquiposRegistrados = _mapper.Map<List<EquipoDTO>>(
                    await _context.Equipos
                        .OrderByDescending(e => e.Id)
                        .Take(5)
                        .ToListAsync()),
                UltimosIncidentes = _mapper.Map<List<HistorialIncidenteDTO>>(
                    await _context.HistorialIncidentes
                        .OrderByDescending(h => h.Fecha)
                        .Take(5)
                        .ToListAsync())
            };

            return reporte;
        }

        // NUEVO MÉTODO PARA REVISAR INCIDENTE
        public async Task<bool> RevisarIncidente(int incidenteId, string comentario, string revisadoPor)
        {
            try
            {
                var incidente = await _context.HistorialIncidentes
                    .FirstOrDefaultAsync(h => h.Id == incidenteId);

                if (incidente == null)
                {
                    _logger.LogWarning("Incidente {IncidenteId} no encontrado para revisión", incidenteId);
                    return false;
                }

                // Marcar como revisado
                incidente.Revisado = true;
                incidente.FechaRevision = DateTime.UtcNow;
                incidente.RevisadoPor = revisadoPor;
                incidente.ComentarioRevision = comentario;

                // Opcional: Cambiar el estado a "Revisado" si está en "Reportado"
                if (incidente.Estado == "Reportado")
                {
                    incidente.Estado = "Revisado";
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Incidente {IncidenteId} marcado como revisado por {Usuario}", incidenteId, revisadoPor);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al revisar el incidente {IncidenteId}", incidenteId);
                throw;
            }
        }

        public async Task<int> ObtenerCountIncidentesNoRevisados(int equipoId)
        {
            return await _context.HistorialIncidentes
                .Where(h => h.EquipoId == equipoId && !h.Revisado)
                .CountAsync();
        }

        public async Task<HistorialIncidenteDTO> ObtenerIncidentePorId(int incidenteId)
        {
            var incidente = await _context.HistorialIncidentes
                .Include(h => h.Equipo)
                .FirstOrDefaultAsync(h => h.Id == incidenteId);

            if (incidente == null) return null;

            return _mapper.Map<HistorialIncidenteDTO>(incidente);
        }
    }
}