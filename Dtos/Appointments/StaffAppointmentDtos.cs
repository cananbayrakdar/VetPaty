using System.ComponentModel.DataAnnotations;

namespace VetPaty.Dtos.Appointments;

// Personel listesinin filtresi; adres çubuğundan gelir (?status=Pending&from=2026-12-16).
public class AppointmentFilter
{
    public const string Valid = "valid"; // iptal ve reddedilenler hariç

    public string? Status { get; set; } // AppointmentStatus adı, "valid" veya boş
    public int? VeterinarianId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

// Reddetme (D71) ve Admin iptali (D111): neden isteğe bağlı, yazılırsa üyeye gösterilir.
public class AppointmentReasonInput
{
    [StringLength(500, ErrorMessage = "Neden en fazla {1} karakter olabilir.")]
    [Display(Name = "Neden (isteğe bağlı, üye görür)")]
    public string? Reason { get; set; }
}

// Muayene notu (F9): randevu başına bir tane.
public class ExaminationNoteInput
{
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string Notes { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Tedavi en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi (isteğe bağlı)")]
    public string? Treatment { get; set; }
}

// Veteriner panelindeki randevu grupları. Bir randevu yalnızca bir grupta yer alır.
public record VetPanelDto(
    List<AppointmentListItem> Pending, List<AppointmentListItem> ToComplete,
    List<AppointmentListItem> Today, List<AppointmentListItem> Upcoming);
