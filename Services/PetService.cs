using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Pets;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;
    private readonly IPetPhotoStorage _photos;

    public PetService(ApplicationDbContext db, IPetPhotoStorage photos)
    {
        _db = db;
        _photos = photos;
    }

    // Sahiplik filtresi tek yerde: üyenin göreceği her sorgu buradan başlar.
    // Arşivdeki (silinmiş ama geçmişi olduğu için saklanan) hayvanlar üyeye gösterilmez.
    private IQueryable<Pet> MyPets(string ownerId) =>
        _db.Pets.Where(p => p.OwnerId == ownerId && p.IsActive);

    public Task<List<Pet>> GetMyPetsAsync(string ownerId) =>
        MyPets(ownerId)
            .AsNoTracking()
            .Include(p => p.Breed)
            .OrderBy(p => p.Name)
            .ToListAsync();

    // Name sütunu Turkish_CI_AS (D102): "ışık" aranınca "IŞIK" da bulunur, ayrıca ToLower gerekmez.
    public Task<List<Pet>> FindMyPetsByNameAsync(string name, string ownerId)
    {
        var trimmed = name.Trim();
        return MyPets(ownerId)
            .AsNoTracking()
            .Include(p => p.Breed)
            .Where(p => p.Name == trimmed)
            .OrderBy(p => p.Id)
            .ToListAsync();
    }

    // Id ve sahip birlikte aranır: Id başkasının hayvanıysa sonuç null, yani "bulunamadı" (S8).
    public Task<Pet?> GetMyPetAsync(int id, string ownerId) =>
        MyPets(ownerId)
            .AsNoTracking()
            .Include(p => p.Breed)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(PetInput input, string ownerId)
    {
        var breedError = await CheckBreedAsync(input);
        if (breedError is not null)
            return ServiceResult<int>.Fail(ServiceErrorType.Validation, breedError);

        // Fotoğraf, kurallar geçtikten sonra kaydedilir: reddedilen formda diske boşuna dosya yazılmaz.
        string? photoPath = null;
        if (input.Photo is not null)
        {
            var saved = await _photos.SaveAsync(input.Photo);
            if (!saved.Succeeded)
                return ServiceResult<int>.Fail(ServiceErrorType.Validation, saved.ErrorMessage!);
            photoPath = saved.Value;
        }

        var pet = new Pet
        {
            OwnerId = ownerId, // sahip formdan değil, giriş yapan kullanıcıdan gelir
            Name = input.Name.Trim(),
            Species = input.Species!.Value,
            BreedId = input.BreedId,
            BirthDate = input.BirthDate!.Value,
            Weight = input.Weight!.Value,
            PhotoPath = photoPath
        };
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Success(pet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, PetInput input, string ownerId)
    {
        var pet = await MyPets(ownerId).FirstOrDefaultAsync(p => p.Id == id);
        if (pet is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        var breedError = await CheckBreedAsync(input);
        if (breedError is not null)
            return ServiceResult.Fail(ServiceErrorType.Validation, breedError);

        var oldPhoto = pet.PhotoPath;
        if (input.Photo is not null)
        {
            var saved = await _photos.SaveAsync(input.Photo);
            if (!saved.Succeeded)
                return ServiceResult.Fail(ServiceErrorType.Validation, saved.ErrorMessage!);
            pet.PhotoPath = saved.Value;
        }
        else if (input.RemovePhoto)
        {
            pet.PhotoPath = null;
        }

        pet.Name = input.Name.Trim();
        pet.Species = input.Species!.Value;
        pet.BreedId = input.BreedId;
        pet.BirthDate = input.BirthDate!.Value;
        pet.Weight = input.Weight!.Value;
        await _db.SaveChangesAsync();

        // Eski dosya, veritabanı güncellendikten sonra silinir (kayıt başarısız olursa eski fotoğraf kaybolmaz).
        if (oldPhoto != pet.PhotoPath)
            _photos.Delete(oldPhoto);
        return ServiceResult.Success();
    }

    // D12 + A8: ileri tarihli aktif randevu → engelle; geçmişi (randevu veya aşı kaydı) → arşivle; yoksa sil.
    public async Task<ServiceResult<DeleteOutcome>> DeleteAsync(int id, string ownerId)
    {
        // Randevu kaydıyla aynı kilit (D110): kontrol ile değişiklik arasına yeni randevu giremez.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockPetAsync(id))
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        var pet = await MyPets(ownerId).FirstOrDefaultAsync(p => p.Id == id);
        if (pet is null)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        var upcoming = await _db.Appointments.Where(a => a.PetId == id).UpcomingLinesAsync();
        if (upcoming.Count > 0)
            return ServiceResult<DeleteOutcome>.Fail(ServiceErrorType.Conflict,
                $"{pet.Name} için {upcoming.Count} ileri tarihli randevu var. Önce bu randevuları iptal edin:\n"
                + string.Join("\n", upcoming));

        var hasHistory = await _db.Appointments.AnyAsync(a => a.PetId == id)
                         || await _db.VaccineRecords.AnyAsync(r => r.PetId == id);
        if (hasHistory)
        {
            // Sağlık geçmişi (aşılar, muayene notları) silinmez; hayvan listeden kalkar.
            pet.IsActive = false;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Archived);
        }

        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        _photos.Delete(pet.PhotoPath);
        return ServiceResult<DeleteOutcome>.Success(DeleteOutcome.Deleted);
    }

    public Task<List<PetBreed>> GetBreedsAsync() =>
        _db.PetBreeds.AsNoTracking().OrderBy(b => b.Name).ToListAsync();

    // D8: bağımlı dropdown tarayıcıda çalışır ama tek başına güvenli değil; ırkın türe ait olduğu sunucuda da kontrol edilir.
    private async Task<string?> CheckBreedAsync(PetInput input)
    {
        if (input.BreedId is null)
            return null; // "Diğer / bilinmiyor"

        var breedSpecies = await _db.PetBreeds
            .Where(b => b.Id == input.BreedId)
            .Select(b => (Species?)b.Species)
            .FirstOrDefaultAsync();
        if (breedSpecies is null)
            return "Seçilen ırk bulunamadı.";
        if (breedSpecies != input.Species)
            return "Seçilen ırk bu türe ait değil.";
        return null;
    }
}
