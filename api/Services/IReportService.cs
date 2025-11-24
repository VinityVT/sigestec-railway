using SIGESTEC.API.DTOs;
using System.Threading.Tasks;

namespace SIGESTEC.API.Services
{
    public interface IReportService
    {
        Task<byte[]> GenerateReportAsync(ReportRequestDTO request);
        Task<byte[]> GenerateTicketsReportAsync(ReportRequestDTO request);
        Task<byte[]> GenerateEquiposReportAsync(ReportRequestDTO request);
    }
}