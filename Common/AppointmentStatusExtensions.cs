using VetPaty.Models.Enums;

namespace VetPaty.Common;

// Durumun ekrandaki Türkçe adı ve Bootstrap rengi tek yerde: liste sayfaları aynı görünümü kullanır.
public static class AppointmentStatusExtensions
{
    public static string ToTurkish(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal edildi",
        _ => status.ToString()
    };

    // RejectionReason sütunu iki durumda kullanılır; başlığı duruma göre değişir (D111).
    public static string ReasonLabel(this AppointmentStatus status) =>
        status == AppointmentStatus.Cancelled ? "İptal nedeni" : "Red nedeni";

    public static string BadgeColor(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "warning",
        AppointmentStatus.Approved => "success",
        AppointmentStatus.Rejected => "danger",
        AppointmentStatus.Completed => "primary",
        _ => "secondary"
    };
}
