namespace VetPaty.Models.Enums;

// Randevu durumu. Veritabanında string saklanır (D11).
public enum AppointmentStatus
{
    Pending,
    Approved,
    Rejected,
    Completed,
    Cancelled
}
