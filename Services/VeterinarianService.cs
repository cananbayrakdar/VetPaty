using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Veterinarians;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    // UserManager da aynı scoped ApplicationDbContext'i kullanır: ikisinin yazdıkları aynı transaction'a girer.
    public VeterinarianService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ============================================================
    // Veteriner
    // ============================================================

    public async Task<List<VeterinarianListItem>> GetAllAsync()
    {
        var rows = await _db.Veterinarians
            .OrderByDescending(v => v.IsActive).ThenBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .Select(v => new
            {
                v.Id, v.User.FirstName, v.User.LastName, v.User.Email, v.IsActive,
                Specialties = v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                ServiceCount = v.ClinicServices.Count,
                AvailabilityCount = v.Availabilities.Count
            })
            .ToListAsync();

        return rows.Select(r => new VeterinarianListItem(r.Id, $"{r.FirstName} {r.LastName}", r.Email ?? "",
            r.IsActive, r.Specialties, r.ServiceCount, r.AvailabilityCount)).ToList();
    }

    public Task<Veterinarian?> GetAsync(int id) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.ClinicServices)
            .Include(v => v.Availabilities)
            .Include(v => v.TimeOffs)
            .AsSplitQuery() // 4 koleksiyon tek JOIN'de satır sayısını katlar; ayrı sorgularla çekilir
            .FirstOrDefaultAsync(v => v.Id == id);

    // Hesap + rol + profil tek transaction'da: biri başarısız olursa hiçbiri kalmaz (yarım veteriner oluşmaz).
    public async Task<ServiceResult<int>> CreateAsync(VeterinarianCreateInput input)
    {
        var selection = await LoadSelectionAsync(input.SpecialtyIds, input.ServiceIds, currentServices: null);
        if (selection.Error is not null)
            return ServiceResult<int>.Fail(ServiceErrorType.Validation, selection.Error);

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = input.Email.Trim(),
            Email = input.Email.Trim(),
            EmailConfirmed = true,
            FirstName = input.FirstName.Trim(),
            LastName = input.LastName.Trim()
        };

        // Parola kuralları ve aynı e-posta kontrolü Identity'de; hata gelirse transaction geri alınır (Dispose).
        var result = await _userManager.CreateAsync(user, input.Password);
        if (result.Succeeded)
            result = await _userManager.AddToRoleAsync(user, AppRoles.Veterinarian);
        if (!result.Succeeded)
            return ServiceResult<int>.Fail(ServiceErrorType.Validation, IdentityErrors(result));

        var vet = new Veterinarian
        {
            UserId = user.Id,
            Bio = Clean(input.Bio),
            Specialties = selection.Specialties,
            ClinicServices = selection.Services
        };
        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
        return ServiceResult<int>.Success(vet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, VeterinarianInput input)
    {
        // Randevu kaydıyla aynı kilit (D110): kontrol ile değişiklik arasına yeni randevu giremez.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockVetAsync(id))
            return ServiceResult.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        var vet = await _db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.ClinicServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Veteriner bulunamadı.");

        var selection = await LoadSelectionAsync(input.SpecialtyIds, input.ServiceIds, vet.ClinicServices);
        if (selection.Error is not null)
            return ServiceResult.Fail(ServiceErrorType.Validation, selection.Error);

        // A8'in eşleşme versiyonu: ileri tarihli randevusu olan hizmet veterinerden kaldırılamaz.
        var removedServiceIds = vet.ClinicServices.Select(s => s.Id).Except(selection.Services.Select(s => s.Id)).ToList();
        if (removedServiceIds.Count > 0)
        {
            var blocking = await _db.Appointments
                .Where(a => a.VeterinarianId == id && removedServiceIds.Contains(a.ClinicServiceId))
                .UpcomingLinesAsync();
            if (blocking.Count > 0)
                return ServiceResult.Fail(ServiceErrorType.Conflict,
                    "Kaldırılan hizmet için ileri tarihli randevular var. Önce bu randevular reddedilmeli veya iptal edilmeli:\n"
                    + string.Join("\n", blocking));
        }

        // Hesap bilgileri UserManager ile: UserName/Email normalize edilir, aynı e-posta kontrolü yapılır.
        vet.User.FirstName = input.FirstName.Trim();
        vet.User.LastName = input.LastName.Trim();
        vet.User.Email = input.Email.Trim();
        vet.User.UserName = input.Email.Trim();
        var result = await _userManager.UpdateAsync(vet.User);
        if (!result.Succeeded)
            return ServiceResult.Fail(ServiceErrorType.Validation, IdentityErrors(result));

        vet.Bio = Clean(input.Bio);
        // Koleksiyonu baştan kurmak yeterli: EF eskiyle karşılaştırıp ara tabloda yalnızca farkı ekler/siler.
        vet.Specialties.Clear();
        selection.Specialties.ForEach(vet.Specialties.Add);
        vet.ClinicServices.Clear();
        selection.Services.ForEach(vet.ClinicServices.Add);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    // D12 + A8: ileri tarihli aktif randevu → engelle; geçmişi (randevu veya aşı kaydı) → arşivle; yoksa sil.
    public async Task<ServiceResult<DeleteOutcome>> DeleteAsync(int id)
    {
        // Randevu kaydıyla aynı kilit (D110): kontrol ile değişiklik arasına yeni randevu giremez.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockVetAsync(id))
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        var vet = await _db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.NotFound, "Veteriner bulunamadı.");

        var upcoming = await _db.Appointments.Where(a => a.VeterinarianId == id).UpcomingLinesAsync();
        if (upcoming.Count > 0)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Conflict,
                $"Dr. {vet.User.FirstName} {vet.User.LastName} için {upcoming.Count} ileri tarihli randevu var. " +
                "Önce bu randevular reddedilmeli veya iptal edilmeli:\n" + string.Join("\n", upcoming));

        var hasHistory = await _db.Appointments.AnyAsync(a => a.VeterinarianId == id)
                         || await _db.VaccineRecords.AnyAsync(r => r.VeterinarianId == id);

        if (hasHistory)
        {
            vet.IsActive = false;
            await _db.SaveChangesAsync();
            // Arşivdeki veteriner giriş yapamaz: hesap süresiz kilitlenir. Security stamp değişince
            // açık oturumu da bir sonraki doğrulamada (Program.cs: 1 dk) sonlanır.
            await _userManager.SetLockoutEndDateAsync(vet.User, DateTimeOffset.MaxValue);
            await _userManager.UpdateSecurityStampAsync(vet.User);
            await transaction.CommitAsync();
            return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Archived);
        }

        // Önce profil (mesai, izin, eşleşmeler cascade ile gider), sonra hesap: User → Veterinarian Restrict (D38).
        _db.Veterinarians.Remove(vet);
        await _db.SaveChangesAsync();
        var result = await _userManager.DeleteAsync(vet.User);
        if (!result.Succeeded)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Validation, IdentityErrors(result));

        await transaction.CommitAsync();
        return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Deleted);
    }

    public async Task<ServiceResult> ReactivateAsync(int id)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Veteriner bulunamadı.");

        // Arşivdeyken klinik saatleri değişmiş olabilir (klinik saat kontrolü yalnızca aktif veterinerlere bakar).
        var hours = await ClinicHoursAsync();
        var outside = vet.Availabilities
            .Where(a => !FitsClinicHours(hours, a.DayOfWeek, a.StartTime, a.EndTime))
            .OrderBy(a => a.DayOfWeek.MondayFirstIndex()).ThenBy(a => a.StartTime)
            .Select(a => $"• {a.DayOfWeek.ToTurkish()} {a.StartTime:HH:mm}–{a.EndTime:HH:mm}")
            .ToList();
        if (outside.Count > 0)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Şu mesailer güncel klinik saatlerinin dışında; önce bunları silin:\n" + string.Join("\n", outside));

        await using var transaction = await _db.Database.BeginTransactionAsync();
        vet.IsActive = true;
        await _db.SaveChangesAsync();
        await _userManager.SetLockoutEndDateAsync(vet.User, null); // hesap kilidi kalkar
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    // ============================================================
    // Haftalık mesai (F5)
    // ============================================================

    public async Task<ServiceResult> AddAvailabilityAsync(int veterinarianId, AvailabilityInput input)
    {
        if (!await _db.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Veteriner bulunamadı.");
        if (input.StartTime is not TimeOnly start || input.EndTime is not TimeOnly end || start >= end)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Bitiş, başlangıçtan sonra olmalı.");

        // Randevular 15 dakikalık aralıklarla üretilir (D23): mesai sınırları da bu ızgaraya oturmalı.
        if (start.Minute % 15 != 0 || end.Minute % 15 != 0)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Saatler 15 dakikalık adımlarla girilmeli (ör. 09:00, 09:15, 09:30).");

        // Kural 1: klinik saatlerine sığmalı.
        var hours = await ClinicHoursAsync();
        if (!FitsClinicHours(hours, input.DayOfWeek, start, end))
        {
            var day = hours[input.DayOfWeek];
            return ServiceResult.Fail(ServiceErrorType.Validation, day.IsClosed
                ? $"Klinik {input.DayOfWeek.ToTurkish()} günü kapalı."
                : $"Mesai klinik saatlerine sığmalı: {input.DayOfWeek.ToTurkish()} {day.Open:HH:mm}–{day.Close:HH:mm}.");
        }

        // Kural 2: aynı gün içindeki mesailerle çakışmamalı. Satırlar arası kural olduğu için check constraint ile yapılamaz.
        // Çakışma: mevcut.Başlangıç < yeni.Bitiş VE yeni.Başlangıç < mevcut.Bitiş (uç uca değmek serbest: 12:00 bitiş, 12:00 başlangıç).
        var overlapping = await _db.VetAvailabilities
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == input.DayOfWeek
                        && a.StartTime < end && start < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();
        if (overlapping is not null)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                $"Bu aralık aynı gündeki {overlapping.StartTime:HH:mm}–{overlapping.EndTime:HH:mm} mesaisiyle çakışıyor.");

        _db.VetAvailabilities.Add(new VetAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = input.DayOfWeek,
            StartTime = start,
            EndTime = end
        });
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId)
    {
        // Randevu kaydıyla aynı kilit (D110): kontrol ile değişiklik arasına yeni randevu giremez.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockVetAsync(veterinarianId))
            return ServiceResult.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        // Satır bu veterinere ait olmalı: başka veterinerin Id'si URL'ye yazılırsa 404 (D17).
        var row = await _db.VetAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);
        if (row is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Mesai kaydı bulunamadı.");

        // Bu mesaiye düşen ileri tarihli aktif randevu varsa silinemez (randevu mesaisiz kalırdı).
        // Haftanın günü SQL'e çevrilmediği için veterinerin ileri tarihli randevuları belleğe alınıp süzülür (sayı küçük).
        var upcoming = await _db.Appointments.Active()
            .Where(a => a.VeterinarianId == veterinarianId && a.StartTime > DateTime.Now)
            .Select(a => new { a.Id, a.StartTime, a.EndTime })
            .ToListAsync();
        var affectedIds = upcoming
            .Where(a => a.StartTime.DayOfWeek == row.DayOfWeek
                        && TimeOnly.FromDateTime(a.StartTime) >= row.StartTime
                        && TimeOnly.FromDateTime(a.EndTime) <= row.EndTime)
            .Select(a => a.Id)
            .ToList();
        if (affectedIds.Count > 0)
        {
            var lines = await _db.Appointments.Where(a => affectedIds.Contains(a.Id)).ToLinesAsync();
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Bu mesaiye düşen ileri tarihli randevular var. Önce bu randevular reddedilmeli veya iptal edilmeli:\n"
                + string.Join("\n", lines));
        }

        _db.VetAvailabilities.Remove(row);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    // ============================================================
    // İzinler (Ö4, A9)
    // ============================================================

    public Task<ServiceResult> AddTimeOffAsync(int veterinarianId, TimeOffInput input) =>
        SaveTimeOffAsync(veterinarianId, timeOffId: null, input);

    public Task<ServiceResult> UpdateTimeOffAsync(int veterinarianId, int timeOffId, TimeOffInput input) =>
        SaveTimeOffAsync(veterinarianId, timeOffId, input);

    // Ekleme ve düzenleme aynı kurallardan geçer; düzenlemede kaydın kendisi çakışma kontrolünden hariç tutulur.
    private async Task<ServiceResult> SaveTimeOffAsync(int veterinarianId, int? timeOffId, TimeOffInput input)
    {
        // Randevu kaydıyla aynı kilit (D110): kontrol ile değişiklik arasına yeni randevu giremez.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockVetAsync(veterinarianId))
            return ServiceResult.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        if (!await _db.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Veteriner bulunamadı.");

        VetTimeOff? timeOff = null;
        if (timeOffId is not null)
        {
            timeOff = await _db.VetTimeOffs.FirstOrDefaultAsync(t => t.Id == timeOffId && t.VeterinarianId == veterinarianId);
            if (timeOff is null)
                return ServiceResult.Fail(ServiceErrorType.NotFound, "İzin kaydı bulunamadı.");
        }

        if (input.StartDateTime is not DateTime start || input.EndDateTime is not DateTime end || start >= end)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Bitiş, başlangıçtan sonra olmalı.");
        if (end <= DateTime.Now)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Tamamen geçmişte kalan bir izin girilemez.");

        // Aynı veterinerin başka bir izniyle çakışmamalı (aynı aralık iki kez girilmesin).
        var overlapsTimeOff = await _db.VetTimeOffs.AnyAsync(t =>
            t.VeterinarianId == veterinarianId && t.Id != timeOffId
            && t.StartDateTime < end && start < t.EndDateTime);
        if (overlapsTimeOff)
            return ServiceResult.Fail(ServiceErrorType.Conflict, "Bu aralıkla çakışan bir izin kaydı zaten var.");

        // A9: aralıkta bekleyen/onaylı randevu varsa izin engellenir, randevular listelenir.
        var blocking = await _db.Appointments.Active()
            .Where(a => a.VeterinarianId == veterinarianId && a.StartTime < end && start < a.EndTime)
            .ToLinesAsync();
        if (blocking.Count > 0)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Bu aralıkta bekleyen veya onaylı randevular var. Önce bu randevular reddedilmeli veya iptal edilmeli:\n"
                + string.Join("\n", blocking));

        if (timeOff is null)
        {
            timeOff = new VetTimeOff { VeterinarianId = veterinarianId };
            _db.VetTimeOffs.Add(timeOff);
        }
        timeOff.StartDateTime = start;
        timeOff.EndDateTime = end;
        timeOff.Reason = Clean(input.Reason);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteTimeOffAsync(int veterinarianId, int timeOffId)
    {
        var timeOff = await _db.VetTimeOffs.FirstOrDefaultAsync(t => t.Id == timeOffId && t.VeterinarianId == veterinarianId);
        if (timeOff is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "İzin kaydı bulunamadı.");

        // İzni kaldırmak veterineri yalnızca müsait yapar; hiçbir kuralı bozmaz.
        _db.VetTimeOffs.Remove(timeOff);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ============================================================
    // Okuma
    // ============================================================

    // LINQ filtreleme: uzmanlık seçilirse yalnızca o uzmanlığa sahip aktif veterinerler (Oturum 11'de API de bunu kullanacak).
    public async Task<List<VeterinarianPublicDto>> GetPublicListAsync(int? specialtyId)
    {
        var rows = await _db.Veterinarians
            .Where(v => v.IsActive)
            .Where(v => specialtyId == null || v.Specialties.Any(s => s.Id == specialtyId))
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .Select(v => new
            {
                v.Id, v.User.FirstName, v.User.LastName, v.Bio,
                Specialties = v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                Services = v.ClinicServices.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.Name).ToList()
            })
            .ToListAsync();

        return rows.Select(r => new VeterinarianPublicDto(
            r.Id, $"Dr. {r.FirstName} {r.LastName}", $"{r.FirstName[..1]}{r.LastName[..1]}",
            r.Bio, r.Specialties, r.Services)).ToList();
    }

    // Veteriner paneli: kayıt userId ile bulunur, yani veteriner yalnızca kendi profilini görebilir (D18, D19).
    public Task<Veterinarian?> GetByUserIdAsync(string userId) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .Include(v => v.TimeOffs)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.UserId == userId && v.IsActive);

    // ============================================================
    // Yardımcılar
    // ============================================================

    private record Selection(List<Specialty> Specialties, List<ClinicService> Services, string? Error);

    // Formdan gelen Id'ler veritabanından doğrulanır: olmayan Id ya da arşivdeki hizmet seçilemez.
    // Düzenlemede, önceden atanmış arşivdeki hizmetler korunur (hizmet aktifleşince eşleşme kaybolmasın).
    private async Task<Selection> LoadSelectionAsync(List<int> specialtyIds, List<int> serviceIds, ICollection<ClinicService>? currentServices)
    {
        var specialties = await _db.Specialties.Where(s => specialtyIds.Contains(s.Id)).ToListAsync();
        var services = await _db.ClinicServices.Where(s => serviceIds.Contains(s.Id) && s.IsActive).ToListAsync();

        if (specialties.Count == 0)
            return new Selection(specialties, services, "En az bir uzmanlık alanı seçilmeli.");
        if (services.Count == 0)
            return new Selection(specialties, services, "En az bir hizmet seçilmeli; hizmeti olmayan veterinere randevu alınamaz.");
        if (specialties.Count != specialtyIds.Distinct().Count() || services.Count != serviceIds.Distinct().Count())
            return new Selection(specialties, services, "Seçilen uzmanlık veya hizmetlerden biri bulunamadı ya da arşivde.");

        if (currentServices is not null)
            services.AddRange(currentServices.Where(s => !s.IsActive && services.All(x => x.Id != s.Id)));

        return new Selection(specialties, services, null);
    }

    private async Task<Dictionary<DayOfWeek, ClinicWorkingHours>> ClinicHoursAsync() =>
        await _db.ClinicWorkingHours.AsNoTracking().ToDictionaryAsync(w => w.DayOfWeek);

    private static bool FitsClinicHours(Dictionary<DayOfWeek, ClinicWorkingHours> hours, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var h = hours[day];
        return !h.IsClosed && h.Open <= start && end <= h.Close;
    }

    private static string IdentityErrors(IdentityResult result) =>
        string.Join("\n", result.Errors.Select(e => e.Description));

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
