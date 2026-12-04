namespace VetPaty.Models.Entities;

public class ClinicWorkingHours
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly? Open { get; set; }
    public TimeOnly? Close { get; set; }
    public bool IsClosed { get; set; }
}
