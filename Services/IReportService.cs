using VetPaty.Common;
using VetPaty.Dtos.Reports;

namespace VetPaty.Services;

// Özet ve rapor sorguları (D21, Ö2).
public interface IReportService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync();
    Task<ServiceResult<List<ServiceReportItem>>> GetServiceReportAsync(DateOnly from, DateOnly to);
}
