using System.ComponentModel.DataAnnotations;
using VetPaty.Common;
using VetPaty.Models.Entities;

namespace VetPaty.Dtos.Catalog;

// Klinik Ayarları sayfasının tek formu: klinik bilgileri + 7 günlük çalışma saatleri (F1, D29).
public class ClinicSettingsInput
{
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [StringLength(100, ErrorMessage = "E-posta en fazla {1} karakter olabilir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    public List<WorkingDayInput> Days { get; set; } = new();

    public static ClinicSettingsInput FromEntity(Clinic c) => new()
    {
        Name = c.Name,
        Address = c.Address,
        Phone = c.Phone,
        Email = c.Email,
        Description = c.Description,
        Days = c.WorkingHours
            .OrderBy(w => w.DayOfWeek.MondayFirstIndex())
            .Select(w => new WorkingDayInput { DayOfWeek = w.DayOfWeek, IsClosed = w.IsClosed, Open = w.Open, Close = w.Close })
            .ToList()
    };
}

// IValidatableObject: tek alana bağlı olmayan (alanlar arası) kural. MVC, alan kuralları geçtikten sonra Validate'i çağırır.
// Kural, veritabanındaki CK_ClinicWorkingHours_OpenClose check constraint'iyle aynıdır (D39).
public class WorkingDayInput : IValidatableObject
{
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly? Open { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly? Close { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsClosed)
            yield break;

        if (Open is null)
            yield return new ValidationResult("Açılış saati zorunludur.", [nameof(Open)]);
        if (Close is null)
            yield return new ValidationResult("Kapanış saati zorunludur.", [nameof(Close)]);
        if (Open is not null && Close is not null && Open >= Close)
            yield return new ValidationResult("Kapanış, açılıştan sonra olmalı.", [nameof(Close)]);
    }
}
