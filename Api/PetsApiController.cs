using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Vaccines;
using VetPaty.Services;

namespace VetPaty.Api;

[ApiController]
[Route("api/pets")]
[Tags("Pets")] // Scalar'daki grup adı
[Authorize(Roles = AppRoles.Member)]
public class PetsApiController : ControllerBase
{
    private readonly IVaccineService _vaccines;

    public PetsApiController(IVaccineService vaccines)
    {
        _vaccines = vaccines;
    }

    // GET /api/pets/5/vaccines — yalnızca sahibi; başkasının hayvanı 404 (S8, D17).
    [HttpGet("{id:int}/vaccines")]
    [ProducesResponseType<VaccineScheduleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetVaccines(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var schedule = await _vaccines.GetMyPetScheduleAsync(id, userId);
        return schedule is null
            ? Problem(detail: "Hayvan bulunamadı.", statusCode: StatusCodes.Status404NotFound)
            : Ok(schedule);
    }
}
