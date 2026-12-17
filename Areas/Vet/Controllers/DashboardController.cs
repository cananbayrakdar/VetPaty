using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Areas.Vet.Controllers;

// Veteriner paneli: aşı uyarıları (Ö9), kendi mesai ve izinleri (A2: düzenleme Admin'de, veteriner görür).
// Randevu grupları burada listelenir; işlemler ortak ClinicAppointmentsController'da.
[Area("Vet")]
[Authorize(Roles = AppRoles.Veterinarian)]
public class DashboardController : Controller
{
    private readonly IVeterinarianService _vets;
    private readonly IVaccineService _vaccines;
    private readonly IAppointmentService _appointments;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(IVeterinarianService vets, IVaccineService vaccines,
        IAppointmentService appointments, UserManager<ApplicationUser> userManager)
    {
        _vets = vets;
        _vaccines = vaccines;
        _appointments = appointments;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        // Id URL'den değil, cookie'deki kimlikten gelir: veteriner başkasının profilini açamaz.
        var userId = _userManager.GetUserId(User)!;
        var vet = await _vets.GetByUserIdAsync(userId);
        if (vet is null)
            return NotFound();

        ViewData["VaccineAlerts"] = await _vaccines.GetAllDueAlertsAsync();
        ViewData["Appointments"] = await _appointments.GetVetPanelAsync(userId);
        return View(vet);
    }
}
