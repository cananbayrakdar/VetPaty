using System.ComponentModel.DataAnnotations;
using VetPaty.Models.Entities;

namespace VetPaty.Dtos.Veterinarians;

// Veteriner düzenleme formu = VeterinarianService girdisi. Hesap (ApplicationUser) ve meslek profili (Veterinarian)
// tek formda: ad, soyad, e-posta hesaba; Bio, uzmanlıklar ve hizmetler profile yazılır (D3).
public class VeterinarianInput
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "E-posta en fazla {1} karakter olabilir.")]
    [Display(Name = "E-posta (giriş adı)")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Tanıtım yazısı en fazla {1} karakter olabilir.")]
    [Display(Name = "Tanıtım yazısı")]
    public string? Bio { get; set; }

    // Checkbox listeleri: işaretlenen her kutu name="SpecialtyIds" value="3" gönderir, model binding List<int>'e toplar.
    [Display(Name = "Uzmanlık alanları")]
    public List<int> SpecialtyIds { get; set; } = new();

    [Display(Name = "Verdiği hizmetler")]
    public List<int> ServiceIds { get; set; } = new();

    public static VeterinarianInput FromEntity(Veterinarian v) => new()
    {
        FirstName = v.User.FirstName,
        LastName = v.User.LastName,
        Email = v.User.Email ?? string.Empty,
        Bio = v.Bio,
        SpecialtyIds = v.Specialties.Select(s => s.Id).ToList(),
        ServiceIds = v.ClinicServices.Select(s => s.Id).ToList()
    };
}

// Oluştururken Admin bir başlangıç parolası belirler. Kurallar (büyük harf, rakam, sembol) Identity'de.
public class VeterinarianCreateInput : VeterinarianInput
{
    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az {2}, en fazla {1} karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç parolası")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola tekrarı zorunludur.")]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola (tekrar)")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
