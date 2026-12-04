namespace VetPaty.Models.Entities;

public class ExaminationNote
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public string Notes { get; set; } = string.Empty;
    public string? Treatment { get; set; }
    public DateTime CreatedAt { get; set; }
}
