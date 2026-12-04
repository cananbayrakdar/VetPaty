using VetPaty.Models.Enums;

namespace VetPaty.Models.Entities;

public class PetBreed
{
    public int Id { get; set; }
    public Species Species { get; set; }
    public string Name { get; set; } = string.Empty;
}
