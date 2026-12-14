using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Catalog;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

public class CatalogService : ICatalogService
{
    private readonly ApplicationDbContext _db;

    // DbContext DI ile gelir; servis ve DbContext aynı isteğin ömrünü paylaşır (Scoped).
    public CatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ===================== Hizmetler =====================

    public Task<List<ClinicService>> GetServicesAsync(bool includeArchived) =>
        _db.ClinicServices
            .AsNoTracking() // yalnızca okuma: EF değişiklik takibi yapmaz, daha hafif
            .Where(s => includeArchived || s.IsActive)
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .ToListAsync();

    public Task<ClinicService?> GetServiceAsync(int id) =>
        _db.ClinicServices.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<int>> CreateServiceAsync(ClinicServiceInput input)
    {
        var name = input.Name.Trim();
        if (await ServiceNameExistsAsync(name, exceptId: null))
            return ServiceResult<int>.Fail(ServiceErrorType.Conflict, "Bu adla bir hizmet zaten var.");

        var service = new ClinicService
        {
            Name = name,
            Description = Clean(input.Description),
            DurationMinutes = input.DurationMinutes,
            Price = input.Price
        };
        _db.ClinicServices.Add(service);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Success(service.Id);
    }

    public async Task<ServiceResult> UpdateServiceAsync(int id, ClinicServiceInput input)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        if (service is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Hizmet bulunamadı.");

        var name = input.Name.Trim();
        if (await ServiceNameExistsAsync(name, exceptId: id))
            return ServiceResult.Fail(ServiceErrorType.Conflict, "Bu adla bir hizmet zaten var.");

        // Fiyat/süre değişikliği eski randevuları etkilemez: randevu kendi kopyasını tutar (snapshot, D10).
        service.Name = name;
        service.Description = Clean(input.Description);
        service.DurationMinutes = input.DurationMinutes;
        service.Price = input.Price;
        await _db.SaveChangesAsync(); // EF yalnızca değişen sütunlar için UPDATE üretir
        return ServiceResult.Success();
    }

    // D12 + A8: ileri tarihli aktif randevu varsa engelle; geçmişi varsa arşivle; hiç randevusu yoksa sil.
    public async Task<ServiceResult<DeleteOutcome>> DeleteServiceAsync(int id)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        if (service is null)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.NotFound, "Hizmet bulunamadı.");

        var upcoming = await UpcomingAppointmentsTextAsync(_db.Appointments.Where(a => a.ClinicServiceId == id));
        if (upcoming.Count > 0)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Conflict,
                $"'{service.Name}' hizmetine bağlı {upcoming.Count} ileri tarihli randevu var. " +
                "Önce bu randevular reddedilmeli veya iptal edilmeli:\n" + string.Join("\n", upcoming));

        if (await _db.Appointments.AnyAsync(a => a.ClinicServiceId == id))
        {
            service.IsActive = false; // geçmiş randevular hizmete bağlı kalır, yeni randevu alınamaz
            await _db.SaveChangesAsync();
            return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Archived);
        }

        // Veteriner–hizmet eşleşmeleri cascade ile silinir (D62).
        _db.ClinicServices.Remove(service);
        await _db.SaveChangesAsync();
        return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Deleted);
    }

    public async Task<ServiceResult> ReactivateServiceAsync(int id)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        if (service is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Hizmet bulunamadı.");

        service.IsActive = true;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Veritabanının collation'ı büyük/küçük harf duyarsız: "genel muayene" de "Genel Muayene" ile eşleşir.
    private Task<bool> ServiceNameExistsAsync(string name, int? exceptId) =>
        _db.ClinicServices.AnyAsync(s => s.Name == name && s.Id != exceptId);

    // ===================== Uzmanlıklar =====================

    public Task<List<SpecialtyListItem>> GetSpecialtiesAsync() =>
        _db.Specialties
            .OrderBy(s => s.Name)
            // Projeksiyon: yalnızca gereken sütunlar; Count SQL'de COUNT olarak hesaplanır.
            .Select(s => new SpecialtyListItem(s.Id, s.Name, s.Veterinarians.Count))
            .ToListAsync();

    public Task<Specialty?> GetSpecialtyAsync(int id) =>
        _db.Specialties.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<int>> CreateSpecialtyAsync(SpecialtyInput input)
    {
        var name = input.Name.Trim();
        if (await _db.Specialties.AnyAsync(s => s.Name == name))
            return ServiceResult<int>.Fail(ServiceErrorType.Conflict, "Bu adla bir uzmanlık zaten var.");

        var specialty = new Specialty { Name = name };
        _db.Specialties.Add(specialty);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Success(specialty.Id);
    }

    public async Task<ServiceResult> UpdateSpecialtyAsync(int id, SpecialtyInput input)
    {
        var specialty = await _db.Specialties.FindAsync(id);
        if (specialty is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Uzmanlık bulunamadı.");

        var name = input.Name.Trim();
        if (await _db.Specialties.AnyAsync(s => s.Name == name && s.Id != id))
            return ServiceResult.Fail(ServiceErrorType.Conflict, "Bu adla bir uzmanlık zaten var.");

        specialty.Name = name;
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Veterinere bağlı uzmanlık silinmez: cascade ile silinseydi veteriner profilleri habersizce değişirdi.
    public async Task<ServiceResult> DeleteSpecialtyAsync(int id)
    {
        var specialty = await _db.Specialties.FindAsync(id);
        if (specialty is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Uzmanlık bulunamadı.");

        var vetNames = await _db.Veterinarians
            .Where(v => v.Specialties.Any(s => s.Id == id))
            .OrderBy(v => v.User.FirstName)
            .Select(v => "• Dr. " + v.User.FirstName + " " + v.User.LastName)
            .ToListAsync();
        if (vetNames.Count > 0)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                $"'{specialty.Name}' uzmanlığı {vetNames.Count} veterinerin profilinde kayıtlı. " +
                "Önce veteriner profillerinden kaldırın:\n" + string.Join("\n", vetNames));

        _db.Specialties.Remove(specialty);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ===================== Yardımcılar =====================

    // A8: ileri tarihli Pending/Approved randevuları "• 15.12.2026 10:00 – Pamuk (Dr. Elif Yılmaz)" biçiminde listeler.
    // Veteriner ve hayvan arşivlemede de (Oturum 05–06) aynı kural geçerli olacak.
    private static async Task<List<string>> UpcomingAppointmentsTextAsync(IQueryable<Appointment> appointments)
    {
        var now = DateTime.Now; // yerel saat (D25)
        var rows = await appointments
            .Where(a => (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                        && a.StartTime > now)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.StartTime, Pet = a.Pet.Name, a.Veterinarian.User.FirstName, a.Veterinarian.User.LastName })
            .ToListAsync();

        return rows.Select(r => $"• {r.StartTime:dd.MM.yyyy HH:mm} – {r.Pet} (Dr. {r.FirstName} {r.LastName})").ToList();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
