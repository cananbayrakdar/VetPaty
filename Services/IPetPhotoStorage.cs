using VetPaty.Common;

namespace VetPaty.Services;

// Hayvan fotoğraflarının diske kaydı (Ö1, D34). Ayrı sınıf: dosya sistemi işi PetService'in iş kurallarından ayrı kalır.
public interface IPetPhotoStorage
{
    // Başarılıysa web yolunu döner: "/uploads/pets/3f2a….jpg"
    Task<ServiceResult<string>> SaveAsync(IFormFile file);
    void Delete(string? webPath);
}
