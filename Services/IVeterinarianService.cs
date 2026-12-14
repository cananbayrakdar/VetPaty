using VetPaty.Common;
using VetPaty.Dtos.Veterinarians;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

// Veteriner hesapları, profilleri, mesai ve izinleri (F3, F4, F5, Ö4).
// Yazma işlemlerini yalnızca Admin yapar (A2); veteriner kendi mesai ve izinlerini GetByUserIdAsync ile görür.
public interface IVeterinarianService
{
    // ---- Veteriner (F3, F4) ----
    Task<List<VeterinarianListItem>> GetAllAsync();
    Task<Veterinarian?> GetAsync(int id); // hesap, uzmanlık, hizmet, mesai ve izinlerle birlikte
    Task<ServiceResult<int>> CreateAsync(VeterinarianCreateInput input);
    Task<ServiceResult> UpdateAsync(int id, VeterinarianInput input);
    Task<ServiceResult<DeleteOutcome>> DeleteAsync(int id);
    Task<ServiceResult> ReactivateAsync(int id);

    // ---- Haftalık mesai (F5) ----
    Task<ServiceResult> AddAvailabilityAsync(int veterinarianId, AvailabilityInput input);
    Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId);

    // ---- İzinler (Ö4, A9) ----
    Task<ServiceResult> AddTimeOffAsync(int veterinarianId, TimeOffInput input);
    Task<ServiceResult> UpdateTimeOffAsync(int veterinarianId, int timeOffId, TimeOffInput input);
    Task<ServiceResult> DeleteTimeOffAsync(int veterinarianId, int timeOffId);

    // ---- Okuma: herkese açık liste ve veteriner paneli ----
    Task<List<VeterinarianPublicDto>> GetPublicListAsync(int? specialtyId);
    Task<Veterinarian?> GetByUserIdAsync(string userId);
}
