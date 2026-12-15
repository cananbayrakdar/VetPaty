using System.ComponentModel.DataAnnotations;

namespace VetPaty.Dtos.Appointments;

// Randevu formu = AppointmentService girdisi (F10). Süre, ücret, bitiş ve durum bilerek yok:
// sunucuda hizmetten hesaplanır, istemcinin göndermesi hiçbir şeyi değiştirmez.
public class AppointmentInput
{
    [Required(ErrorMessage = "Hayvan seçin.")]
    [Display(Name = "Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner seçin.")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? OwnerNote { get; set; }
}
