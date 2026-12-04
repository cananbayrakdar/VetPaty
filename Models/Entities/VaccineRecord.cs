namespace VetPaty.Models.Entities;

public class VaccineRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
}
