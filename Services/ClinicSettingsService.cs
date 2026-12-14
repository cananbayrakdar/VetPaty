using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Catalog;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

public class ClinicSettingsService : IClinicSettingsService
{
    private readonly ApplicationDbContext _db;

    public ClinicSettingsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Clinic> GetAsync()
    {
        // Klinik kaydı migration'daki HasData ile gelir; her zaman vardır (First).
        var clinic = await _db.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours) // ilişkili tabloyu aynı sorguda getir (JOIN)
            .FirstAsync();

        // Pazartesi'den başlayan sıralama SQL'e çevrilemez; 7 satır bellekte sıralanır.
        clinic.WorkingHours = clinic.WorkingHours.OrderBy(w => w.DayOfWeek.MondayFirstIndex()).ToList();
        return clinic;
    }

    public async Task<ServiceResult> UpdateAsync(ClinicSettingsInput input)
    {
        // Servis, kendisine gelen veriye körü körüne güvenmez: form dışından gelen istek de buradan geçer.
        if (input.Days.Count != 7 || input.Days.Select(d => d.DayOfWeek).Distinct().Count() != 7)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Haftanın 7 günü için saat bilgisi gönderilmeli.");
        if (input.Days.Any(d => !d.IsClosed && (d.Open is null || d.Close is null || d.Open >= d.Close)))
            return ServiceResult.Fail(ServiceErrorType.Validation, "Açık günlerde açılış ve kapanış dolu olmalı, kapanış açılıştan sonra gelmeli.");

        var days = input.Days.ToDictionary(d => d.DayOfWeek);

        // Kural: aktif veterinerlerin mesaileri klinik saatlerine sığmalı (Oturum 05'teki mesai kuralının diğer yüzü).
        // Randevular da mesaiye sığmak zorunda olduğu için bu kontrol dolaylı olarak randevuları da korur.
        var availabilities = await _db.VetAvailabilities
            .Where(a => a.Veterinarian.IsActive)
            .Select(a => new { a.DayOfWeek, a.StartTime, a.EndTime, a.Veterinarian.User.FirstName, a.Veterinarian.User.LastName })
            .ToListAsync();

        var outside = availabilities
            .Where(a =>
            {
                var day = days[a.DayOfWeek];
                return day.IsClosed || a.StartTime < day.Open || a.EndTime > day.Close;
            })
            .OrderBy(a => a.DayOfWeek.MondayFirstIndex()).ThenBy(a => a.StartTime)
            .Select(a => $"• Dr. {a.FirstName} {a.LastName} – {a.DayOfWeek.ToTurkish()} {a.StartTime:HH\\:mm}–{a.EndTime:HH\\:mm}")
            .ToList();

        if (outside.Count > 0)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Yeni çalışma saatleri şu veteriner mesailerini dışarıda bırakıyor. " +
                "Önce bu mesaileri değiştirin:\n" + string.Join("\n", outside));

        var clinic = await _db.Clinics.Include(c => c.WorkingHours).FirstAsync();
        clinic.Name = input.Name.Trim();
        clinic.Address = input.Address.Trim();
        clinic.Phone = input.Phone.Trim();
        clinic.Email = input.Email.Trim();
        clinic.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

        foreach (var row in clinic.WorkingHours)
        {
            var day = days[row.DayOfWeek];
            row.IsClosed = day.IsClosed;
            // Kapalı günde saat tutulmaz (check constraint ile tutarlı, D39).
            row.Open = day.IsClosed ? null : day.Open;
            row.Close = day.IsClosed ? null : day.Close;
        }

        await _db.SaveChangesAsync(); // klinik + 7 satır tek SaveChanges: EF hepsini tek transaction'da yazar
        return ServiceResult.Success();
    }
}
