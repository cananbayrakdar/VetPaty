namespace VetPaty.Dtos.Appointments;

// "uygun_saatler" aracının cevabı: asistanın ihtiyacı kadar, yalnızca boş saatler ("09:00").
public record FreeSlotsDto(int VeterinarianId, string VeterinarianName, List<string> FreeTimes, string? Reason);
