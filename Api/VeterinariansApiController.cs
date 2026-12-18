using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetPaty.Dtos.Appointments;
using VetPaty.Dtos.Veterinarians;
using VetPaty.Services;

namespace VetPaty.Api;

// REST API (F14). [ApiController]: eksik veya bozuk parametrede action hiç çalışmadan 400 + hata açıklaması döner.
// View değil JSON döner; iş kuralı burada değil, MVC ve MCP'nin de kullanacağı serviste (S9).
[ApiController]
[Route("api/veterinarians")]
[Tags("Veterinarians")] // Scalar'daki grup adı
public class VeterinariansApiController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    private readonly IVeterinarianService _veterinarians;

    public VeterinariansApiController(IAppointmentService appointments, IVeterinarianService veterinarians)
    {
        _appointments = appointments;
        _veterinarians = veterinarians;
    }

    // GET /api/veterinarians?specialtyId=2 — specialtyId yoksa tüm aktif hekimler.
    [HttpGet]
    [ProducesResponseType<List<VeterinarianPublicDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] int? specialtyId) =>
        Ok(await _veterinarians.GetPublicListAsync(specialtyId));

    // GET /api/veterinarians/available?serviceId=1&date=2026-12-21
    // Uygun saat çıkmaması hata değildir: 200 döner, nedenler listede yazar.
    [HttpGet("available")]
    [ProducesResponseType<List<VeterinarianAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery, BindRequired] int serviceId, [FromQuery, BindRequired] DateOnly date)
    {
        var result = await _appointments.GetAvailabilityAsync(serviceId, date);
        return result.Succeeded ? Ok(result.Value) : this.ToProblem(result);
    }
}
