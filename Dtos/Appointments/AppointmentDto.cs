namespace VetPaty.Dtos.Appointments;

// REST API'nin ve MCP'nin döndürdüğü randevu. Durum sayı değil metindir ("Pending").
public record AppointmentDto(
    int Id, string PetName, string ServiceName, string VeterinarianName,
    DateTime StartTime, DateTime EndTime, int DurationMinutes, decimal Price, string Status)
{
    public static AppointmentDto From(AppointmentListItem a) => new(
        a.Id, a.PetName, a.ServiceName, a.VeterinarianName,
        a.StartTime, a.EndTime, a.DurationMinutes, a.Price, a.Status.ToString());
}
