using VetPaty.Dtos.Veterinarians;
using VetPaty.Models.Entities;

namespace VetPaty.Models.ViewModels;

// Admin "Mesai ve İzinler" sayfası: mevcut kayıtlar + iki ayrı form (yeni mesai, yeni izin).
// Form alanları önekli gelir (NewAvailability.StartTime); controller [Bind(Prefix)] ile ayırır.
public class VetScheduleViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public AvailabilityInput NewAvailability { get; set; } = new();
    public TimeOffInput NewTimeOff { get; set; } = new();
}
