using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Models.Enums;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Personelin "Hastalar" sayfaları: tüm hayvanlar ve aşı geçmişleri (D15).
// Admin ve veteriner aynı ekranı kullandığı için area dışında tek controller var; kopya kod yok.
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Veterinarian)]
public class PatientsController : Controller
{
    private readonly IVaccineService _vaccines;

    public PatientsController(IVaccineService vaccines)
    {
        _vaccines = vaccines;
    }

    public async Task<IActionResult> Index(string? search, Species? species, bool archived = false)
    {
        ViewData["Search"] = search;
        ViewData["Species"] = species;
        ViewData["Archived"] = archived;
        return View(await _vaccines.GetPatientsAsync(search, species, archived));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _vaccines.GetPatientAsync(id);
        return pet is null ? NotFound() : View(pet);
    }
}
