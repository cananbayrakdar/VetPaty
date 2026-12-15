namespace VetPaty.Dtos.Appointments;

// Bir veterinerin seçilen gündeki saatleri. Reason yalnızca o gün hiç uygun saat yoksa dolar (ör. "Salı günü çalışmıyor").
public record VeterinarianAvailabilityDto(
    int VeterinarianId, string FullName, string? Reason, List<SlotDto> Slots);

// 15 dakikalık adımlarla üretilen bir başlangıç saati. Uygun değilse nedeni yazar (Ö5).
// Herkese açık uçtan döner: randevunun sahibi, hayvanı veya iznin sebebi burada yer almaz.
public record SlotDto(DateTime Start, DateTime End, bool IsAvailable, string? Reason);
