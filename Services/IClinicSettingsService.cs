using VetPaty.Common;
using VetPaty.Dtos.Catalog;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

// Tek klinik (D1): klinik CRUD yerine tek kaydın okunması ve düzenlenmesi (D29).
public interface IClinicSettingsService
{
    // Klinik + çalışma saatleri (Pazartesi'den başlayarak sıralı).
    Task<Clinic> GetAsync();
    Task<ServiceResult> UpdateAsync(ClinicSettingsInput input);
}
