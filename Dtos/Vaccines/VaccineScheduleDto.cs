namespace VetPaty.Dtos.Vaccines;

// Bir hayvanın aşı takvimi: REST API ve MCP aynı modeli döner.
public record VaccineScheduleDto(
    int PetId, string PetName, List<VaccineDoseDto> History, List<VaccineNextDoseDto> NextDoses);

public record VaccineDoseDto(string VaccineName, DateOnly AdministeredDate, DateOnly? NextDueDate, string? VeterinarianName);

// Yalnızca her aşının son kaydındaki "sonraki doz"; yeni dozu yapılmış aşının eski tarihi yer almaz (D101).
public record VaccineNextDoseDto(string VaccineName, DateOnly DueDate, bool IsOverdue);
