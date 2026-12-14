using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Catalog;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// Klinik bilgileri ve 7 günlük çalışma saatleri tek sayfada (F1, D29).
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClinicSettingsController : Controller
{
    private readonly IClinicSettingsService _settings;

    public ClinicSettingsController(IClinicSettingsService settings)
    {
        _settings = settings;
    }

    public async Task<IActionResult> Edit() =>
        View(ClinicSettingsInput.FromEntity(await _settings.GetAsync()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicSettingsInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await _settings.UpdateAsync(input);
        if (!result.Succeeded)
        {
            // Formun üstündeki özet alanında gösterilir (ör. dışarıda kalan veteriner mesailerinin listesi).
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(input);
        }

        TempData["Success"] = "Klinik ayarları kaydedildi.";
        return RedirectToAction(nameof(Edit));
    }
}
