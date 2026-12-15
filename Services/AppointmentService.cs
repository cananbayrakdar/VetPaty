using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Appointments;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

public class AppointmentService : IAppointmentService
{
    private const int SlotMinutes = 15;
    private const int MaxDaysAhead = 90;

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilityAsync(int serviceId, DateOnly date)
    {
        var dateError = CheckDate(date);
        if (dateError is not null)
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorType.Validation, dateError);

        var service = await _db.ClinicServices.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null)
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorType.Validation, "Hizmet bulunamadı.");

        var hours = await GetClinicHoursAsync(date);
        var vetDays = await LoadVetDaysAsync(
            _db.Veterinarians.Where(v => v.IsActive && v.ClinicServices.Any(s => s.Id == serviceId)), date);

        var now = DateTime.Now;
        return ServiceResult<List<VeterinarianAvailabilityDto>>.Success(
            vetDays.Select(vet => BuildAvailability(vet, hours, date, service.DurationMinutes, now)).ToList());
    }

    private static string? CheckDate(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today)
            return "Geçmiş bir tarih seçilemez.";
        if (date > today.AddDays(MaxDaysAhead))
            return $"En fazla {MaxDaysAhead} gün sonrası için randevu alınabilir.";
        return null;
    }

    // ---------- Saat üretimi (D23) ----------

    private static VeterinarianAvailabilityDto BuildAvailability(
        VetDay vet, ClinicWorkingHours hours, DateOnly date, int durationMinutes, DateTime now)
    {
        var slots = new List<SlotDto>();
        if (!hours.IsClosed)
        {
            // Her mesai aralığında 15 dakikalık adımlarla başlangıç saati üretilir: 09:00, 09:15, 09:30...
            foreach (var shift in vet.Shifts)
            {
                var shiftEnd = date.ToDateTime(shift.EndTime);
                for (var start = date.ToDateTime(shift.StartTime); start < shiftEnd; start = start.AddMinutes(SlotMinutes))
                {
                    var end = start.AddMinutes(durationMinutes);
                    var problem = FindProblem(start, end, hours, vet, now);
                    slots.Add(new SlotDto(start, end, problem is null, problem));
                }
            }
        }

        string? reason = null;
        if (hours.IsClosed)
            reason = $"Klinik {date.DayOfWeek.ToTurkish()} günü kapalı.";
        else if (slots.Count == 0)
            reason = $"{date.DayOfWeek.ToTurkish()} günü çalışmıyor.";
        else if (!slots.Any(s => s.IsAvailable))
            reason = "Bu gün için uygun saat yok.";

        return new VeterinarianAvailabilityDto(vet.Id, vet.FullName, reason, slots);
    }

    // Bir saatin uygunluğuna karar veren TEK yer (ARCHITECTURE §5, kural 4–8).
    // Uygunsa null, değilse kullanıcıya gösterilecek neden döner.
    private static string? FindProblem(DateTime start, DateTime end, ClinicWorkingHours hours, VetDay vet, DateTime now)
    {
        // 4. Geçmiş bir zaman değil mi?
        if (start <= now)
            return "Bu saat geçti.";

        // 5. Başlangıç ve bitiş klinik saatlerine sığıyor mu?
        var date = DateOnly.FromDateTime(start);
        if (hours.IsClosed)
            return $"Klinik {date.DayOfWeek.ToTurkish()} günü kapalı.";
        if (start < date.ToDateTime(hours.Open!.Value) || end > date.ToDateTime(hours.Close!.Value))
            return $"Klinik saatleri dışında ({hours.Open:HH:mm}–{hours.Close:HH:mm}).";

        // 6. Başlangıç ve bitiş AYNI mesai aralığına sığıyor mu? Öğle arasını aşan randevu verilmez.
        var shift = vet.Shifts.FirstOrDefault(s =>
            start >= date.ToDateTime(s.StartTime) && start < date.ToDateTime(s.EndTime));
        if (shift is null)
            return "Veterinerin mesai saatleri dışında.";
        if (end > date.ToDateTime(shift.EndTime))
            return $"Hizmet {(end - start).TotalMinutes:0} dk sürüyor, mesai bitişine ({shift.EndTime:HH:mm}) sığmıyor.";

        // 7. Veteriner izinli değil mi? İznin sebebi bilerek yazılmaz.
        if (vet.TimeOffs.Any(t => t.Start < end && start < t.End))
            return "Veteriner izinli.";

        // 8. Çakışma: mevcut.Başlangıç < yeni.Bitiş VE yeni.Başlangıç < mevcut.Bitiş. Uç uca randevu çakışma değildir.
        var busy = vet.Busy.FirstOrDefault(b => b.Start < end && start < b.End);
        if (busy is not null)
            return $"{busy.Start:HH:mm}–{busy.End:HH:mm} arası dolu.";

        return null;
    }

    // ---------- Veri okuma ----------

    private Task<ClinicWorkingHours> GetClinicHoursAsync(DateOnly date) =>
        _db.ClinicWorkingHours.AsNoTracking().FirstAsync(h => h.DayOfWeek == date.DayOfWeek);

    // Verilen veterinerlerin o günkü mesaisi, izinleri ve aktif randevuları.
    private async Task<List<VetDay>> LoadVetDaysAsync(IQueryable<Veterinarian> vets, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var dayOfWeek = date.DayOfWeek;

        var rows = await vets
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .Select(v => new
            {
                v.Id, v.User.FirstName, v.User.LastName,
                Shifts = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .Select(a => new Shift(a.StartTime, a.EndTime)).ToList(),
                TimeOffs = v.TimeOffs
                    .Where(t => t.StartDateTime < dayEnd && dayStart < t.EndDateTime)
                    .Select(t => new Period(t.StartDateTime, t.EndDateTime)).ToList()
            })
            .ToListAsync();

        // Tüm veterinerlerin randevuları tek sorguda gelir; veteriner başına ayrı sorgu atılmaz.
        var vetIds = rows.Select(r => r.Id).ToList();
        var appointments = await _db.Appointments.Active()
            .Where(a => vetIds.Contains(a.VeterinarianId) && a.StartTime < dayEnd && dayStart < a.EndTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        return rows.Select(r => new VetDay(
            r.Id, $"Dr. {r.FirstName} {r.LastName}", r.Shifts, r.TimeOffs,
            appointments.Where(a => a.VeterinarianId == r.Id).Select(a => new Period(a.StartTime, a.EndTime)).ToList()
        )).ToList();
    }

    // Yalnızca bu servisin içinde kullanılan küçük taşıyıcılar.
    private record Shift(TimeOnly StartTime, TimeOnly EndTime);
    private record Period(DateTime Start, DateTime End);
    private record VetDay(int Id, string FullName, List<Shift> Shifts, List<Period> TimeOffs, List<Period> Busy);
}
