using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Auth;
using VetPaty.Common;
using VetPaty.Dtos.Appointments;
using VetPaty.Services;

namespace VetPaty.Api;

// Adı bilerek MVC'deki AppointmentsController'dan farklı: ikisi aynı adı taşıyınca sayfalardaki
// asp-controller="Appointments" asp-action="Create" linkleri API adresine (/api/appointments) üretiliyordu.
[ApiController]
[Route("api/appointments")]
[Tags("Appointments")] // Scalar'daki grup adı
[Authorize(Roles = AppRoles.Member)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsApiController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("{id:int}")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id)
    {
        var appointment = await _appointments.GetMyAppointmentAsync(id, CurrentUserId);
        return appointment is null
            ? Problem(detail: "Randevu bulunamadı.", statusCode: StatusCodes.Status404NotFound)
            : Ok(AppointmentDto.From(appointment));
    }

    // POST /api/appointments — web formuyla aynı servis: aynı 10 kural, aynı kilitler (S9).
    // 201 cevabının Location başlığı yeni kaydın adresidir (yukarıdaki GET).
    [HttpPost]
    [ValidateApiAntiforgery]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(AppointmentInput input)
    {
        var result = await _appointments.CreateAsync(input, CurrentUserId);
        if (!result.Succeeded)
            return this.ToProblem(result);

        var created = await _appointments.GetMyAppointmentAsync(result.Value, CurrentUserId);
        return CreatedAtAction(nameof(Get), new { id = result.Value }, AppointmentDto.From(created!));
    }
}
