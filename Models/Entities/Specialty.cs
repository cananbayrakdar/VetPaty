namespace VetPaty.Models.Entities;

public class Specialty
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
