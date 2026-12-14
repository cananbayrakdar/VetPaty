using VetPaty.Common;
using VetPaty.Dtos.Catalog;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

// Klinik hizmetleri ve uzmanlıklar. Bu kayıtların sahibi yok, yalnızca Admin değiştirir;
// yetki controller'daki [Authorize(Roles = Admin)] ile sağlanır, bu yüzden metotlar userId almaz.
public interface ICatalogService
{
    // ---- Hizmetler (F2) ----
    Task<List<ClinicService>> GetServicesAsync(bool includeArchived);
    Task<ClinicService?> GetServiceAsync(int id);
    Task<ServiceResult<int>> CreateServiceAsync(ClinicServiceInput input);
    Task<ServiceResult> UpdateServiceAsync(int id, ClinicServiceInput input);
    Task<ServiceResult<DeleteOutcome>> DeleteServiceAsync(int id);
    Task<ServiceResult> ReactivateServiceAsync(int id);

    // ---- Uzmanlıklar (F4, A3) ----
    Task<List<SpecialtyListItem>> GetSpecialtiesAsync();
    Task<Specialty?> GetSpecialtyAsync(int id);
    Task<ServiceResult<int>> CreateSpecialtyAsync(SpecialtyInput input);
    Task<ServiceResult> UpdateSpecialtyAsync(int id, SpecialtyInput input);
    Task<ServiceResult> DeleteSpecialtyAsync(int id);
}
