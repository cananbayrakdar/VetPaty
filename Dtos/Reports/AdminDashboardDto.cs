namespace VetPaty.Dtos.Reports;

// Admin dashboard'undaki özet kartların sayıları (F16, Ö9).
public record AdminDashboardDto(
    int PendingAppointments,
    int TodayAppointments,
    int ActiveVeterinarians,
    int Members,
    int ActivePets,
    int ActiveServices);
