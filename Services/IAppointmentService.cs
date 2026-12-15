using VetPaty.Common;
using VetPaty.Dtos.Appointments;

namespace VetPaty.Services;

// Randevular (F10, F11). Uygun saat sorgusu herkese açık olduğu için userId almaz.
public interface IAppointmentService
{
    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilityAsync(int serviceId, DateOnly date);
}
