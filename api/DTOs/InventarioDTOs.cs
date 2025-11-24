// DTOs/InventarioDTOs.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class InventarioDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; }
        public string Descripcion { get; set; }
        public int StockActual { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaActualizacion { get; set; }
    }

    public class InventarioCreacionDTO
    {
        [Required(ErrorMessage = "El nombre del artículo es requerido")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "La categoría es requerida")]
        public string Categoria { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres")]
        public string Descripcion { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock debe ser un número positivo")]
        public int StockActual { get; set; } = 0;
    }

    public class AjusteStockDTO
    {
        [Required]
        public int ArticuloId { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "El stock debe ser un número positivo")]
        public int NuevoStock { get; set; }
    }

    // Clase para definir categorías fijas
    public static class CategoriasInventario
    {
        public const string ComponentesComputadora = "Componentes de Computadora";
        public const string Perifericos = "Periféricos";
        public const string SuministrosOficina = "Suministros de Oficina";
        public const string LimpiezaGeneral = "Limpieza General";
        public const string LimpiezaPC = "Limpieza de PC";
        public const string Mobiliario = "Mobiliario";
        public const string EquiposElectronicos = "Equipos Electrónicos";
        public const string Herramientas = "Herramientas";
        public const string MaterialEscritorio = "Material de Escritorio";
        public const string Otros = "Otros";

        public static readonly List<string> Todas = new List<string>
        {
            ComponentesComputadora,
            Perifericos,
            SuministrosOficina,
            LimpiezaGeneral,
            LimpiezaPC,
            Mobiliario,
            EquiposElectronicos,
            Herramientas,
            MaterialEscritorio,
            Otros
        };
        public static readonly Dictionary<string, string> DisplayValues = new Dictionary<string, string>
        {
            { "🖥️ Componentes de Computadora", ComponentesComputadora },
            { "⌨️ Periféricos", Perifericos },
            { "📄 Suministros de Oficina", SuministrosOficina },
            { "🧹 Limpieza General", LimpiezaGeneral },
            { "💻 Limpieza de PC", LimpiezaPC },
            { "🪑 Mobiliario", Mobiliario },
            { "🔌 Equipos Electrónicos", EquiposElectronicos },
            { "🛠️ Herramientas", Herramientas },
            { "✏️ Material de Escritorio", MaterialEscritorio },
            { "📦 Otros", Otros }
        };
    }
}