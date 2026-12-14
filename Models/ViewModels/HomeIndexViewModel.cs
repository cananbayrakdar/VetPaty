using VetPaty.Models.Entities;

namespace VetPaty.Models.ViewModels;

// Landing sayfasının verisi (D59): aktif hizmetler ve klinik bilgileri + çalışma saatleri.
// Veterinerler Oturum 05'te VeterinarianService'ten eklenecek.
public class HomeIndexViewModel
{
    public List<ClinicService> Services { get; set; } = new();
    public Clinic Clinic { get; set; } = null!;
}
