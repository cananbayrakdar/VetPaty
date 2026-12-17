using VetPaty.Models.Enums;
using VetPaty.Services;

namespace VetPaty.Dtos.Appointments;

// Üye ve personel ekranlarındaki randevu (F12). Süre ve ücret hizmetten değil, randevuya kopyalanan değerlerden gelir (D10).
public record AppointmentListItem
{
    public int Id { get; init; }
    public int PetId { get; init; }
    public int VeterinarianId { get; init; }
    public int ClinicServiceId { get; init; }

    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public int DurationMinutes { get; init; }
    public decimal Price { get; init; }
    public AppointmentStatus Status { get; init; }

    public string PetName { get; init; } = string.Empty;
    public string OwnerName { get; init; } = string.Empty;
    public string VeterinarianName { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;

    public string? OwnerNote { get; init; }
    public string? RejectionReason { get; init; } // Rejected: red nedeni, Cancelled: iptal nedeni (D111)
    public DateTime CreatedAt { get; init; }
    public DateTime? StatusChangedAt { get; init; }

    public string? ExaminationNotes { get; init; }
    public string? Treatment { get; init; }

    // Butonların görünürlüğü servisle aynı kuraldan gelir. Güvenlik değildir: servis işlemi ayrıca kontrol eder.
    public bool Can(AppointmentAction action) =>
        AppointmentRules.Check(action, Status, StartTime, DateTime.Now) is null;
}
