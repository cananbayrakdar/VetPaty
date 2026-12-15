using VetPaty.Models.Enums;

namespace VetPaty.Dtos.Appointments;

// Randevu listesindeki satır (F12). Süre ve ücret hizmetten değil, randevuya kopyalanan değerlerden gelir (D10).
public record AppointmentListItem(
    int Id, DateTime StartTime, DateTime EndTime, string PetName, string VeterinarianName,
    string ServiceName, int DurationMinutes, decimal Price, AppointmentStatus Status,
    string? OwnerNote, string? RejectionReason);
