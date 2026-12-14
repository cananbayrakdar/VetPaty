using System.ComponentModel.DataAnnotations;
using VetPaty.Models.Entities;

namespace VetPaty.Dtos.Catalog;

// Hem Admin formunun modeli hem CatalogService'in girdisi: ayrı ViewModel + DTO çifti yazmıyoruz.
// Kurallar veritabanı kurallarıyla aynı (HasMaxLength, check constraint'ler).
public class ClinicServiceInput
{
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalı.")]
    [Display(Name = "Süre (dakika)")]
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0d, 100000d, ErrorMessage = "Ücret {1} ile {2} ₺ arasında olmalı.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    public static ClinicServiceInput FromEntity(ClinicService s) => new()
    {
        Name = s.Name,
        Description = s.Description,
        DurationMinutes = s.DurationMinutes,
        Price = s.Price
    };
}
