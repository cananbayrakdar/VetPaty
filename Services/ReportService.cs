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
}
