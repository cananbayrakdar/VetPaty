using VetPaty.Dtos.Veterinarians;
using VetPaty.Models.Entities;

namespace VetPaty.Models.ViewModels;

// Landing sayfasının verisi (D59): aktif hizmetler, aktif veterinerler, klinik bilgileri + çalışma saatleri.
public class HomeIndexViewModel
{
    public List<ClinicService> Services { get; set; } = new();
    public List<VeterinarianPublicDto> Veterinarians { get; set; } = new();
    public Clinic Clinic { get; set; } = null!;
}
