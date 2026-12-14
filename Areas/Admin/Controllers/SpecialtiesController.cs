using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Catalog;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// Uzmanlık alanları CRUD (A3). Seed verisi başlangıç listesidir.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class SpecialtiesController : Controller
{
    private readonly ICatalogService _catalog;

    public SpecialtiesController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    public async Task<IActionResult> Index() => View(await _catalog.GetSpecialtiesAsync());

    public IActionResult Create() => View(new SpecialtyInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await _catalog.CreateSpecialtyAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(input.Name), result.ErrorMessage!);
            return View(input);
        }

        TempData["Success"] = $"'{input.Name.Trim()}' uzmanlığı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _catalog.GetSpecialtyAsync(id);
        return specialty is null ? NotFound() : View(new SpecialtyInput { Name = specialty.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await _catalog.UpdateSpecialtyAsync(id, input);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(input.Name), result.ErrorMessage!);
            return View(input);
        }

        TempData["Success"] = $"'{input.Name.Trim()}' uzmanlığı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await _catalog.GetSpecialtyAsync(id);
        return specialty is null ? NotFound() : View(specialty);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _catalog.DeleteSpecialtyAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Uzmanlık silindi.";
        else
            TempData["Error"] = result.ErrorMessage; // bağlı veterinerler listelenir

        return RedirectToAction(nameof(Index));
    }
}
