using VetPaty.Models.Enums;

namespace VetPaty.Services;

public enum AppointmentAction
{
    Approve,
    Reject,
    CancelByMember,
    CancelByAdmin,
    Edit,
    Complete,
    WriteNote,
    Delete
}

// Randevu durum geçişlerinin TEK yeri: hangi durumda, hangi zamanda hangi işlem yapılabilir?
// Servis işlemi buna göre reddeder, ekran butonları buna göre gösterir. Kimin yapabileceği burada değil,
// servisteki sahiplik sorgusunda kontrol edilir.
public static class AppointmentRules
{
    // İşlem yapılabiliyorsa null, yapılamıyorsa nedeni döner.
    public static string? Check(AppointmentAction action, AppointmentStatus status, DateTime start, DateTime now)
    {
        var started = start <= now;
        return action switch
        {
            AppointmentAction.Approve when status != AppointmentStatus.Pending => "Yalnızca bekleyen randevu onaylanabilir.",
            AppointmentAction.Approve when started => "Başlangıç saati geçmiş randevu onaylanamaz.", // D44

            AppointmentAction.Reject when status != AppointmentStatus.Pending => "Yalnızca bekleyen randevu reddedilebilir.",

            AppointmentAction.CancelByMember when status is not (AppointmentStatus.Pending or AppointmentStatus.Approved)
                => "Yalnızca bekleyen veya onaylanmış randevu iptal edilebilir.",
            AppointmentAction.CancelByAdmin when status != AppointmentStatus.Approved
                => "Yalnızca onaylanmış randevu iptal edilebilir; bekleyen randevuyu reddedin.",
            AppointmentAction.CancelByMember or AppointmentAction.CancelByAdmin when started
                => "Başlangıç saati geçmiş randevu iptal edilemez.",

            AppointmentAction.Edit when status != AppointmentStatus.Pending => "Yalnızca bekleyen randevu düzenlenebilir.",
            AppointmentAction.Edit when started => "Başlangıç saati geçmiş randevu düzenlenemez.",

            AppointmentAction.Complete when status != AppointmentStatus.Approved => "Yalnızca onaylanmış randevu tamamlanabilir.",
            AppointmentAction.Complete when !started => "Henüz başlamamış randevu tamamlanamaz.", // D24

            AppointmentAction.WriteNote when status != AppointmentStatus.Completed
                => "Muayene notu yalnızca tamamlanmış randevuya yazılabilir.",

            AppointmentAction.Delete when status == AppointmentStatus.Completed => "Tamamlanmış randevu silinemez.", // D13

            _ => null
        };
    }
}
