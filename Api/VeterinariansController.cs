using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetPaty.Dtos.Appointments;
using VetPaty.Services;

namespace VetPaty.Api;

// REST API (F14). [ApiController]: eksik veya bozuk parametrede action hiç çalışmadan 400 + hata açıklaması döner.
// View değil JSON döner; iş kuralı burada değil, MVC ve MCP'nin de kullanacağı serviste (S9).
[ApiController]
[Route("api/veterinarians")]
public class VeterinariansController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    public VeterinariansController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    // GET /api/veterinarians/available?serviceId=1&date=2026-12-21
    // Uygun saat çıkmaması hata değildir: 200 döner, nedenler listede yazar.
    [HttpGet("available")]
    [ProducesResponseType<List<VeterinarianAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery, BindRequired] int serviceId, [FromQuery, BindRequired] DateOnly date)
    {
        var result = await _appointments.GetAvailabilityAsync(serviceId, date);
        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);
    }
}
