using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Vaccines;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

public class VaccineService : IVaccineService
{
    private const int UpcomingDays = 30;

    private readonly ApplicationDbContext _db;

    public VaccineService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Değiştirilebilir kayıtlar: düzenleme ve silme buradan başlar. Arşivdeki hayvanın geçmişi
    // salt okunurdur; onun kaydı burada bulunmaz → controller 404 döner.
    private IQueryable<VaccineRecord> EditableRecords() =>
        _db.VaccineRecords.Where(r => r.Pet.IsActive);

    // ---------- Personel: hastalar ----------

    public Task<List<PatientListItem>> GetPatientsAsync(string? search, Species? species, bool includeArchived)
    {
        var query = _db.Pets.AsQueryable();

        if (!includeArchived)
            query = query.Where(p => p.IsActive);

        if (species is not null)
            query = query.Where(p => p.Species == species);

        // Ad sütunları Turkish_CI_AS: "ışık" araması "IŞIK" adını da bulur.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(p => p.Name.Contains(s)
                                     || (p.Owner.FirstName + " " + p.Owner.LastName).Contains(s));
        }

        return query
            .OrderBy(p => p.Name)
            .Select(p => new PatientListItem(
                p.Id, p.Name, p.Species, p.Breed!.Name, p.BirthDate,
                p.Owner.FirstName + " " + p.Owner.LastName, p.VaccineRecords.Count, p.IsActive))
            .ToListAsync();
    }

    public Task<Pet?> GetPatientAsync(int petId) =>
        _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Breed)
            .Include(p => p.VaccineRecords.OrderByDescending(r => r.AdministeredDate))
                .ThenInclude(r => r.Veterinarian!.User)
            .FirstOrDefaultAsync(p => p.Id == petId);

    // ---------- Personel: aşı CRUD ----------

    public Task<VaccineRecord?> GetAsync(int id) =>
        EditableRecords()
            .AsNoTracking()
            .Include(r => r.Pet)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(int petId, VaccineInput input, string currentUserId)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.IsActive);
        if (pet is null)
            return ServiceResult<int>.Fail(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        if (input.AdministeredDate < pet.BirthDate)
            return ServiceResult<int>.Fail(ServiceErrorType.Validation, BeforeBirthMessage(pet));

        // Kaydı giren veterinerse onun Id'si yazılır; Admin'in veteriner profili olmadığı için null kalır.
        var veterinarianId = await _db.Veterinarians
            .Where(v => v.UserId == currentUserId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();

        var record = new VaccineRecord { PetId = petId, VeterinarianId = veterinarianId };
        Apply(record, input);
        _db.VaccineRecords.Add(record);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Success(record.Id);
    }

    // Hayvan ve hekim değişmez: kaydı ilk kimin girdiği geçmiş bilgisidir.
    public async Task<ServiceResult> UpdateAsync(int id, VaccineInput input)
    {
        var record = await EditableRecords().Include(r => r.Pet).FirstOrDefaultAsync(r => r.Id == id);
        if (record is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Aşı kaydı bulunamadı.");

        if (input.AdministeredDate < record.Pet.BirthDate)
            return ServiceResult.Fail(ServiceErrorType.Validation, BeforeBirthMessage(record.Pet));

        Apply(record, input);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var record = await EditableRecords().FirstOrDefaultAsync(r => r.Id == id);
        if (record is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Aşı kaydı bulunamadı.");

        _db.VaccineRecords.Remove(record);
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private static void Apply(VaccineRecord record, VaccineInput input)
    {
        record.VaccineName = input.VaccineName.Trim();
        record.AdministeredDate = input.AdministeredDate!.Value;
        record.NextDueDate = input.NextDueDate;
        record.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
    }

    private static string BeforeBirthMessage(Pet pet) =>
        $"Uygulama tarihi, hayvanın doğum tarihinden ({pet.BirthDate:dd.MM.yyyy}) önce olamaz.";

    // ---------- Üye ----------

    public async Task<List<VaccineRecord>?> GetMyPetVaccinesAsync(int petId, string ownerId)
    {
        // Önce sahiplik: başkasının veya arşivdeki hayvan "yok" sayılır (D17, D18).
        if (!await _db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive))
            return null;

        return await _db.VaccineRecords
            .AsNoTracking()
            .Where(r => r.PetId == petId)
            .Include(r => r.Veterinarian!.User)
            .OrderByDescending(r => r.AdministeredDate).ThenByDescending(r => r.Id)
            .ToListAsync();
    }

    public async Task<VaccineScheduleDto?> GetMyPetScheduleAsync(int petId, string ownerId)
    {
        var records = await GetMyPetVaccinesAsync(petId, ownerId); // sahiplik kontrolü burada
        if (records is null)
            return null;

        var petName = await _db.Pets.Where(p => p.Id == petId).Select(p => p.Name).FirstAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        // Kayıtlar yeniden eskiye sıralı: her aşı adının ilk kaydı, o aşının son dozudur (D101).
        var nextDoses = records
            .GroupBy(r => r.VaccineName, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => g.First())
            .Where(r => r.NextDueDate is not null)
            .OrderBy(r => r.NextDueDate)
            .Select(r => new VaccineNextDoseDto(r.VaccineName, r.NextDueDate!.Value, r.NextDueDate < today))
            .ToList();

        var history = records.Select(r => new VaccineDoseDto(
            r.VaccineName, r.AdministeredDate, r.NextDueDate,
            r.Veterinarian is null ? null : $"Dr. {r.Veterinarian.User.FirstName} {r.Veterinarian.User.LastName}")).ToList();

        return new VaccineScheduleDto(petId, petName, history, nextDoses);
    }

    // ---------- Uyarılar (Ö9) ----------

    public Task<VaccineAlerts> GetMyDueAlertsAsync(string ownerId) =>
        BuildAlertsAsync(_db.VaccineRecords.Where(r => r.Pet.OwnerId == ownerId));

    public Task<VaccineAlerts> GetAllDueAlertsAsync() => BuildAlertsAsync(_db.VaccineRecords);

    private async Task<VaccineAlerts> BuildAlertsAsync(IQueryable<VaccineRecord> records)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var limit = today.AddDays(UpcomingDays);

        var items = await records
            .Where(r => r.Pet.IsActive && r.NextDueDate != null && r.NextDueDate <= limit)
            // Aynı aşının daha yeni dozu yapılmışsa eski kaydın "sonraki doz" tarihi artık geçersizdir.
            .Where(r => !_db.VaccineRecords.Any(newer =>
                newer.PetId == r.PetId
                && newer.VaccineName == r.VaccineName
                && (newer.AdministeredDate > r.AdministeredDate
                    || (newer.AdministeredDate == r.AdministeredDate && newer.Id > r.Id))))
            .OrderBy(r => r.NextDueDate)
            .Select(r => new VaccineDueItem(
                r.PetId, r.Pet.Name, r.Pet.Owner.FirstName + " " + r.Pet.Owner.LastName,
                r.VaccineName, r.NextDueDate!.Value))
            .ToListAsync();

        return new VaccineAlerts(
            items.Where(i => i.NextDueDate < today).ToList(),
            items.Where(i => i.NextDueDate >= today).ToList());
    }
}
