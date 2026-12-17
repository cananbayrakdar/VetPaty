using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Reports;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var today = DateTime.Today;        // bugün 00:00 (yerel saat, D25)
        var tomorrow = today.AddDays(1);

        // Her CountAsync tek bir SELECT COUNT(*) sorgusudur; satırlar belleğe çekilmez.
        // Sorgular sırayla await edilir: aynı DbContext üzerinde eşzamanlı sorgu çalıştırılamaz.
        var pending = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);

        var todayCount = await _db.Appointments.CountAsync(a =>
            a.StartTime >= today && a.StartTime < tomorrow
            && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected);

        var vets = await _db.Veterinarians.CountAsync(v => v.IsActive);

        // Üye = Member rolündeki kullanıcılar: AspNetUserRoles ile AspNetRoles tablolarının JOIN'i.
        var members = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.Name == AppRoles.Member
            select ur.UserId).CountAsync();

        var pets = await _db.Pets.CountAsync(p => p.IsActive);
        var services = await _db.ClinicServices.CountAsync(s => s.IsActive);

        return new AdminDashboardDto(pending, todayCount, vets, members, pets, services);
    }

    // Hizmet bazında randevu sayısı ve ciro. Ücret hizmetten değil randevudan okunur (D10): hizmete sonradan
    // zam gelse de geçmişin cirosu değişmez.
    public async Task<ServiceResult<List<ServiceReportItem>>> GetServiceReportAsync(DateOnly from, DateOnly to)
    {
        if (from > to)
            return ServiceResult<List<ServiceReportItem>>.Fail(
                ServiceErrorType.Validation, "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue); // bitiş günü dahil

        // GroupBy SQL'de çalışır (GROUP BY + COUNT + SUM): randevular belleğe çekilmez.
        var rows = await _db.Appointments
            .Where(a => a.StartTime >= start && a.StartTime <= end
                        && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
            .GroupBy(a => new { a.ClinicServiceId, a.ClinicService.Name })
            .Select(g => new ServiceReportItem(
                g.Key.ClinicServiceId, g.Key.Name, g.Count(),
                g.Count(a => a.Status == AppointmentStatus.Completed),
                g.Sum(a => a.Status == AppointmentStatus.Completed ? a.Price : 0)))
            .ToListAsync();

        return ServiceResult<List<ServiceReportItem>>.Success(
            rows.OrderByDescending(r => r.Revenue).ThenBy(r => r.ServiceName).ToList());
    }
}
