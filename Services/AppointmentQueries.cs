using Microsoft.EntityFrameworkCore;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

// Birden fazla serviste kullanılan randevu sorguları. Servis değil, yardımcı: DbContext tutmaz,
// kendisine verilen sorguya (IQueryable) koşul ekler.
public static class AppointmentQueries
{
    // "Aktif" randevu: çakışma, arşivleme ve izin kurallarında hesaba katılan durumlar (ARCHITECTURE §5).
    public static IQueryable<Appointment> Active(this IQueryable<Appointment> query) =>
        query.Where(a => a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved);

    // A8, A9: engelleyen randevuları kullanıcıya "• 21.12.2026 10:00 – Pamuk (Dr. Elif Yılmaz)" biçiminde listeler.
    public static async Task<List<string>> ToLinesAsync(this IQueryable<Appointment> query)
    {
        var rows = await query
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.StartTime, Pet = a.Pet.Name, a.Veterinarian.User.FirstName, a.Veterinarian.User.LastName })
            .ToListAsync();

        return rows.Select(r => $"• {r.StartTime:dd.MM.yyyy HH:mm} – {r.Pet} (Dr. {r.FirstName} {r.LastName})").ToList();
    }

    // İleri tarihli aktif randevular (A8): arşivlemeyi ve eşleşme kaldırmayı engeller.
    public static Task<List<string>> UpcomingLinesAsync(this IQueryable<Appointment> query) =>
        query.Active().Where(a => a.StartTime > DateTime.Now).ToLinesAsync();
}
