using VetPaty.Models.Enums;

namespace VetPaty.Dtos.Vaccines;

// Personelin "Hastalar" listesindeki bir satır.
public record PatientListItem(
    int Id, string Name, Species Species, string? BreedName, DateOnly BirthDate,
    string OwnerName, int VaccineCount, bool IsActive);

// Zamanı gelen tek bir aşı.
public record VaccineDueItem(int PetId, string PetName, string OwnerName, string VaccineName, DateOnly NextDueDate);

// Aşı uyarıları (Ö9): tarihi geçmiş olanlar ve 30 gün içinde gelecek olanlar ayrı listelerde.
public record VaccineAlerts(List<VaccineDueItem> Overdue, List<VaccineDueItem> Upcoming);
