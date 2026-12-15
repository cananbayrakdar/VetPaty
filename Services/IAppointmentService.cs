using VetPaty.Common;
using VetPaty.Dtos.Appointments;

namespace VetPaty.Services;

// Randevular (F10, F11). Uygun saat sorgusu herkese açık olduğu için userId almaz;
// üyenin işlemleri ownerId alır (D19): sahiplik serviste kontrol edilir.
public interface IAppointmentService
{
    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilityAsync(int serviceId, DateOnly date);

    Task<List<AppointmentListItem>> GetMyAppointmentsAsync(string ownerId);
    Task<ServiceResult<int>> CreateAsync(AppointmentInput input, string ownerId);
}
