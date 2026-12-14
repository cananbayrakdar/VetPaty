using VetPaty.Dtos.Reports;

namespace VetPaty.Services;

// Özet ve rapor sorguları (D21). Hizmet bazında ciro raporu (Ö2) Oturum 11'de eklenecek.
public interface IReportService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync();
}
