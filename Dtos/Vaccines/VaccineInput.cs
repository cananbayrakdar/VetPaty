using System.ComponentModel.DataAnnotations;
using VetPaty.Models.Entities;

namespace VetPaty.Dtos.Vaccines;

// Aşı formu = VaccineService girdisi (F8, D84). PetId ve VeterinarianId bilerek yok:
// hayvan URL'den, hekim giriş yapan kullanıcıdan gelir; formdan gönderilseler de bağlanacak alan bulunmaz.
public class VaccineInput : IValidatableObject
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly? AdministeredDate { get; set; }

    // Boş = tek dozluk aşı veya sonraki doz planlanmadı.
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Not")]
    public string? Notes { get; set; }

    // Birden fazla alanı ilgilendiren kurallar. "Doğumdan önce olamaz" hayvan verisi istediği için serviste.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Uygulama tarihi gelecekte olamaz.", [nameof(AdministeredDate)]);
        else if (NextDueDate <= AdministeredDate)
            yield return new ValidationResult("Sonraki doz, uygulama tarihinden sonra olmalı.", [nameof(NextDueDate)]);
        else if (NextDueDate > AdministeredDate?.AddYears(5))
            yield return new ValidationResult("Sonraki doz en fazla 5 yıl sonrası olabilir.", [nameof(NextDueDate)]);
    }

    public static VaccineInput FromEntity(VaccineRecord r) => new()
    {
        VaccineName = r.VaccineName,
        AdministeredDate = r.AdministeredDate,
        NextDueDate = r.NextDueDate,
        Notes = r.Notes
    };
}
