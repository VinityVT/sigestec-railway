using System;
using System.ComponentModel.DataAnnotations;

namespace SIGESTEC.API.DTOs
{
    public class ReportRequestDTO
    {
        [Required]
        public string ReportType { get; set; } = null!;

        public string? Format { get; set; } = "Excel";

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public string? FilterBy { get; set; }

        public string? FilterValue { get; set; }
    }
}
