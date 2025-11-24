namespace SIGESTEC.API.DTOs
{
    public class EstadisticasTicketsDTO
    {
        public required int TotalTickets { get; set; }
        public required int TicketsResueltos { get; set; }
        public required Dictionary<string, int> PorEstado { get; set; }
        public double? TiempoPromedioResolucionHoras { get; set; }
        public required Dictionary<string, int> ProblemasFrecuentes { get; set; }
    }
}