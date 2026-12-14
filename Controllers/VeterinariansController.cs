using Microsoft.AspNetCore.Mvc;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Herkese açık veteriner tanıtım sayfası: /Veterinarians?specialtyId=2 (uzmanlığa göre LINQ filtresi).
// Admin'in Areas/Admin/Controllers/VeterinariansController'ı ile aynı adı taşır; area farklı olduğu için karışmaz.
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vets;
    private readonly ICatalogService _catalog;

    public VeterinariansController(IVeterinarianService vets, ICatalogService catalog)
    {
        _vets = vets;
        _catalog = catalog;
    }

    public async Task<IActionResult> Index(int? specialtyId)
    {
        ViewData["Specialties"] = await _catalog.GetSpecialtiesAsync();
        ViewData["SpecialtyId"] = specialtyId;
        return View(await _vets.GetPublicListAsync(specialtyId));
    }
}
