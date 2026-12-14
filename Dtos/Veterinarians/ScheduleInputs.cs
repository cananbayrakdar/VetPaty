using System.ComponentModel.DataAnnotations;

namespace VetPaty.Dtos.Veterinarians;

// Haftalık mesai satırı (F5). Bir güne birden fazla satır olabilir (öğle arası: 09–12 ve 13–18).
public class AvailabilityInput : IValidatableObject
{
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime is not null && EndTime is not null && StartTime >= EndTime)
            yield return new ValidationResult("Bitiş, başlangıçtan sonra olmalı.", [nameof(EndTime)]);
    }
}

// İzin / kapalı zaman (Ö4). Tarih + saat: yarım günlük izin de girilebilir.
public class TimeOffInput : IValidatableObject
{
    [Required(ErrorMessage = "Başlangıç zorunludur.")]
    [Display(Name = "Başlangıç")]
    public DateTime? StartDateTime { get; set; }

    [Required(ErrorMessage = "Bitiş zorunludur.")]
    [Display(Name = "Bitiş")]
    public DateTime? EndDateTime { get; set; }

    [StringLength(200, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Reason { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDateTime is not null && EndDateTime is not null && StartDateTime >= EndDateTime)
            yield return new ValidationResult("Bitiş, başlangıçtan sonra olmalı.", [nameof(EndDateTime)]);
    }
}
