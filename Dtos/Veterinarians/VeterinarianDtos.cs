namespace VetPaty.Dtos.Veterinarians;

// Admin listesi için satır.
public record VeterinarianListItem(
    int Id, string FullName, string Email, bool IsActive,
    List<string> Specialties, int ServiceCount, int AvailabilityCount);

// Herkese açık tanıtım (landing ve /Veterinarians). E-posta gibi kişisel bilgi taşımaz.
public record VeterinarianPublicDto(
    int Id, string FullName, string Initials, string? Bio,
    List<string> Specialties, List<string> Services);
