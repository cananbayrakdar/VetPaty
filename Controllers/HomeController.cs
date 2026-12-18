using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Models;
using VetPaty.Models.ViewModels;
using VetPaty.Services;

namespace VetPaty.Controllers;

public class HomeController : Controller
{
    private readonly ICatalogService _catalog;
    private readonly IClinicSettingsService _settings;
    private readonly IVeterinarianService _vets;

    public HomeController(ICatalogService catalog, IClinicSettingsService settings, IVeterinarianService vets)
    {
        _catalog = catalog;
        _settings = settings;
        _vets = vets;
    }

    // Landing artık statik dizilerden değil servislerden beslenir (D59). Arşivdeki hizmetler gösterilmez.
    public async Task<IActionResult> Index()
    {
        var model = new HomeIndexViewModel
        {
            Services = await _catalog.GetServicesAsync(includeArchived: false),
            Veterinarians = await _vets.GetPublicListAsync(specialtyId: null),
            Clinic = await _settings.GetAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Program.cs'teki UseStatusCodePagesWithReExecute buraya gelir; durum kodu (ör. 404) cevapta zaten yazılıdır.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus() => View(Response.StatusCode);
}
