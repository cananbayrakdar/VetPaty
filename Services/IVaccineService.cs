using VetPaty.Common;
using VetPaty.Dtos.Vaccines;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

// Aşı kayıtları (F8). Personel (Admin, Veteriner) tüm hayvanlarda tam CRUD yapar (D16);
// üye yalnızca kendi hayvanının kayıtlarını görür, bu yüzden üye metotları ownerId alır (D19).
public interface IVaccineService
{
    // ---- Personel: hastalar ----
    Task<List<PatientListItem>> GetPatientsAsync(string? search, Species? species, bool includeArchived);
    Task<Pet?> GetPatientAsync(int petId); // arşivdekiler dahil: geçmiş salt okunur görülebilir

    // ---- Personel: aşı CRUD (yalnızca aktif hayvanlar) ----
    Task<VaccineRecord?> GetAsync(int id);
    Task<ServiceResult<int>> CreateAsync(int petId, VaccineInput input, string currentUserId);
    Task<ServiceResult> UpdateAsync(int id, VaccineInput input);
    Task<ServiceResult> DeleteAsync(int id);

    // ---- Üye ----
    Task<List<VaccineRecord>?> GetMyPetVaccinesAsync(int petId, string ownerId); // null = hayvan yok veya başkasının
    Task<VaccineScheduleDto?> GetMyPetScheduleAsync(int petId, string ownerId); // REST API ve MCP

    // ---- Uyarılar (Ö9) ----
    Task<VaccineAlerts> GetMyDueAlertsAsync(string ownerId);
    Task<VaccineAlerts> GetAllDueAlertsAsync();
}
