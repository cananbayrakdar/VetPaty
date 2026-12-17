namespace VetPaty.Dtos.Reports;

// Hizmet bazında rapor satırı (Ö2). AppointmentCount: iptal ve red hariç; Revenue: yalnızca tamamlananların ücreti.
public record ServiceReportItem(
    int ServiceId, string ServiceName, int AppointmentCount, int CompletedCount, decimal Revenue);
