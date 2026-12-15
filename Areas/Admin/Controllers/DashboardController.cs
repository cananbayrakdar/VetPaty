using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// [Area]: bu controller'ı /Admin/... adreslerine ve Areas/Admin/Views klasörüne bağlar.
// [Authorize(Roles)]: giriş yapmamış → Login'e (302), Admin olmayan → AccessDenied'e yönlendirilir.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly IReportService _reports;
    private readonly IVaccineService _vaccines;

    public DashboardController(IReportService reports, IVaccineService vaccines)
    {
        _reports = reports;
        _vaccines = vaccines;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["VaccineAlerts"] = await _vaccines.GetAllDueAlertsAsync();
        return View(await _reports.GetAdminDashboardAsync());
    }
}
