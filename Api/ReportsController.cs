using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetPaty.Common;
using VetPaty.Dtos.Reports;
using VetPaty.Services;

namespace VetPaty.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    // GET /api/reports/services?from=2026-12-01&to=2026-12-31 (iki gün de dahil)
    [HttpGet("services")]
    [ProducesResponseType<List<ServiceReportItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetServices([FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to)
    {
        var result = await _reports.GetServiceReportAsync(from, to);
        return result.Succeeded ? Ok(result.Value) : this.ToProblem(result);
    }
}
