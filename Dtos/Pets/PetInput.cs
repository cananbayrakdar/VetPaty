using System.ComponentModel.DataAnnotations;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Dtos.Pets;

// Üyenin hayvan formu = PetService girdisi (F7). Kurallar veritabanıyla aynı (HasMaxLength, CK_Pets_Weight).
public class PetInput : IValidatableObject
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    // Nullable + [Required]: formda "Seçin" boş seçeneği gelirse Türkçe "Tür zorunludur." mesajı çıkar.
    [Required(ErrorMessage = "Tür zorunludur.")]
    [Display(Name = "Tür")]
    public Species? Species { get; set; }

    // Boş = "Diğer / bilinmiyor" (D8). Irkın türe ait olduğu serviste de kontrol edilir.
    [Display(Name = "Irk")]
    public int? BreedId { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01d, 999.99d, ErrorMessage = "Kilo {1} ile {2} kg arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Weight { get; set; }

    // Fotoğraf isteğe bağlı (Ö1). Dosya yalnızca MVC formundan gelir; kontrolleri PetPhotoStorage yapar.
    [Display(Name = "Fotoğraf")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (BirthDate > today)
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", [nameof(BirthDate)]);
        if (BirthDate < today.AddYears(-50))
            yield return new ValidationResult("Doğum tarihi 50 yıldan eski olamaz.", [nameof(BirthDate)]);
    }

    public static PetInput FromEntity(Pet p) => new()
    {
        Name = p.Name,
        Species = p.Species,
        BreedId = p.BreedId,
        BirthDate = p.BirthDate,
        Weight = p.Weight
    };
}
