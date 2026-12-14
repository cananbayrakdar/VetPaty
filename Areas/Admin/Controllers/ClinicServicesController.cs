using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Catalog;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// Klinik hizmetleri tam CRUD (F2). Controller yalnızca HTTP işini yapar (form al, sonuç göster);
// iş kuralları (aynı ad, arşivleme, A8) CatalogService'tedir (S9).
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClinicServicesController : Controller
{
    private readonly ICatalogService _catalog;

    public ClinicServicesController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    public async Task<IActionResult> Index() =>
        View(await _catalog.GetServicesAsync(includeArchived: true));

    // ---------- Create ----------

    public IActionResult Create() => View(new ClinicServiceInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicServiceInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await _catalog.CreateServiceAsync(input);
        if (!result.Succeeded)
        {
            // Tek olası hata: aynı ad (Conflict) → Ad alanının altında gösterilir.
            ModelState.AddModelError(nameof(input.Name), result.ErrorMessage!);
            return View(input);
        }

        TempData["Success"] = $"'{input.Name.Trim()}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index)); // Post/Redirect/Get: yenilemede form tekrar gönderilmez
    }

    // ---------- Edit ----------

    public async Task<IActionResult> Edit(int id)
    {
        var service = await _catalog.GetServiceAsync(id);
        if (service is null)
            return NotFound();

        ViewData["IsActive"] = service.IsActive;
        return View(ClinicServiceInput.FromEntity(service));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicServiceInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await _catalog.UpdateServiceAsync(id, input);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(input.Name), result.ErrorMessage!);
            return View(input);
        }

        TempData["Success"] = $"'{input.Name.Trim()}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete ----------

    // GET: onay sayfası. Silme asla GET ile yapılmaz (bir link tıklaması kayıt silmemeli).
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _catalog.GetServiceAsync(id);
        return service is null ? NotFound() : View(service);
    }

    // ActionName("Delete"): URL aynı (/Admin/ClinicServices/Delete/5), C# metot adı farklı
    // çünkü GET ve POST aynı parametreyle (int id) aynı adı taşıyamaz.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _catalog.DeleteServiceAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (!result.Succeeded)
            TempData["Error"] = result.ErrorMessage; // A8: ileri tarihli randevular listelenir
        else if (result.Value == DeleteOutcome.Archived)
            TempData["Success"] = "Hizmetin geçmiş randevuları olduğu için silinmedi, arşivlendi. Yeni randevularda görünmeyecek.";
        else
            TempData["Success"] = "Hizmet silindi.";

        return RedirectToAction(nameof(Index));
    }

    // ---------- Arşivden çıkarma ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        var result = await _catalog.ReactivateServiceAsync(id);
        if (!result.Succeeded)
            return NotFound();

        TempData["Success"] = "Hizmet yeniden aktif.";
        return RedirectToAction(nameof(Index));
    }
}
