namespace SIGESTEC.API.DTOs
{
    public class ConfiguracionSistemaDTO
    {
        public string Clave { get; set; }
        public string Valor { get; set; }
        public string Descripcion { get; set; }
    }

    public class ActualizarConfiguracionDTO
    {
        public string Clave { get; set; }
        public string Valor { get; set; }
    }
}