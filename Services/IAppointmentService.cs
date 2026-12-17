using VetPaty.Common;
using VetPaty.Dtos.Appointments;

namespace VetPaty.Services;

// Randevular (F9–F13). Uygun saat sorgusu herkese açık olduğu için userId almaz; diğer metotlar alır (D19).
// Sahiplik serviste kontrol edilir: üye kendi, veteriner kendi, Admin tüm randevulara ulaşır; gerisi "bulunamadı" (D17).
public interface IAppointmentService
{
    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilityAsync(int serviceId, DateOnly date);

    // ---- Üye ----
    Task<List<AppointmentListItem>> GetMyAppointmentsAsync(string ownerId);
    Task<AppointmentListItem?> GetMyAppointmentAsync(int id, string ownerId);
    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetEditAvailabilityAsync(int id, int serviceId, DateOnly date, string ownerId);
    Task<ServiceResult<int>> CreateAsync(AppointmentInput input, string ownerId);
    Task<ServiceResult<int>> UpdateAsync(int id, AppointmentInput input, string ownerId);
    Task<ServiceResult> CancelAsync(int id, string ownerId);

    // ---- Personel: isAdmin false ise yalnızca currentUserId'nin kendi randevuları ----
    Task<List<AppointmentListItem>> GetForStaffAsync(AppointmentFilter filter, string currentUserId, bool isAdmin);
    Task<AppointmentListItem?> GetForStaffAsync(int id, string currentUserId, bool isAdmin);
    Task<VetPanelDto> GetVetPanelAsync(string currentUserId);
    // seenStart: personelin ekranda gördüğü başlangıç. Üye bu arada saati değiştirdiyse işlem reddedilir (D125).
    Task<ServiceResult> ApproveAsync(int id, DateTime seenStart, string currentUserId, bool isAdmin);
    Task<ServiceResult> RejectAsync(int id, DateTime seenStart, AppointmentReasonInput input, string currentUserId, bool isAdmin);
    Task<ServiceResult> CompleteAsync(int id, DateTime seenStart, string currentUserId, bool isAdmin);
    Task<ServiceResult> SaveNoteAsync(int id, ExaminationNoteInput input, string currentUserId, bool isAdmin);

    // ---- Yalnızca Admin (rol kontrolü controller'da) ----
    Task<ServiceResult> CancelByAdminAsync(int id, AppointmentReasonInput input);
    Task<ServiceResult> DeleteAsync(int id);
}
