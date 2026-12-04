using VetPaty.Models.Enums;

namespace VetPaty.Models.Entities;

public class Pet
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public Species Species { get; set; }
    public int? BreedId { get; set; }
    public PetBreed? Breed { get; set; }
    public DateOnly BirthDate { get; set; }
    public decimal Weight { get; set; }
    public string? PhotoPath { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
