namespace VetPaty.Models.Entities;

public class ClinicService
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
