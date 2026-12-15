using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Areas.Vet.Controllers;

// Veteriner paneli: aşı uyarıları (Ö9), kendi mesai ve izinleri (A2: düzenleme Admin'de, veteriner görür).
// Randevular (onay/red, muayene notu) Oturum 10'da buraya eklenecek.
[Area("Vet")]
[Authorize(Roles = AppRoles.Veterinarian)]
public class DashboardController : Controller
{
    private readonly IVeterinarianService _vets;
    private readonly IVaccineService _vaccines;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(IVeterinarianService vets, IVaccineService vaccines, UserManager<ApplicationUser> userManager)
    {
        _vets = vets;
        _vaccines = vaccines;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        // Id URL'den değil, cookie'deki kimlikten gelir: veteriner başkasının profilini açamaz.
        var vet = await _vets.GetByUserIdAsync(_userManager.GetUserId(User)!);
        if (vet is null)
            return NotFound();

        ViewData["VaccineAlerts"] = await _vaccines.GetAllDueAlertsAsync();
        return View(vet);
    }
}
