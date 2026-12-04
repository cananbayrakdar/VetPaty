namespace VetPaty.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string? Bio { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
    public ICollection<ClinicService> ClinicServices { get; set; } = new List<ClinicService>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<VetTimeOff> TimeOffs { get; set; } = new List<VetTimeOff>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
