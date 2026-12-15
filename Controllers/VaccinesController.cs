using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Vaccines;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Aşı kaydı ekleme, düzenleme, silme (F8): yalnızca personel (D16). Listeleme Patients/Details sayfasında.
// Arşivdeki hayvanın kayıtları servis tarafından "bulunamadı" sayılır → 404.
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Veterinarian)]
public class VaccinesController : Controller
{
    private readonly IVaccineService _vaccines;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinesController(IVaccineService vaccines, UserManager<ApplicationUser> userManager)
    {
        _vaccines = vaccines;
        _userManager = userManager;
    }

    // ---------- Create ----------

    // [FromQuery]: hayvan yalnızca adresten okunur. Olmasaydı form gövdesine eklenen PetId, adrestekinin önüne geçerdi.
    public async Task<IActionResult> Create([FromQuery] int petId)
    {
        var pet = await _vaccines.GetPatientAsync(petId);
        if (pet is null || !pet.IsActive)
            return NotFound();

        SetPet(pet);
        return View(new VaccineInput { AdministeredDate = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromQuery] int petId, VaccineInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vaccines.CreateAsync(petId, input, _userManager.GetUserId(User)!);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı eklendi.";
                return RedirectToPatient(petId);
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var pet = await _vaccines.GetPatientAsync(petId);
        if (pet is null || !pet.IsActive)
            return NotFound();
        SetPet(pet);
        return View(input);
    }

    // ---------- Edit ----------

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccines.GetAsync(id);
        if (record is null)
            return NotFound();

        SetPet(record.Pet);
        return View(VaccineInput.FromEntity(record));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccineInput input)
    {
        var record = await _vaccines.GetAsync(id);
        if (record is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _vaccines.UpdateAsync(id, input);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı güncellendi.";
                return RedirectToPatient(record.PetId);
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        SetPet(record.Pet);
        return View(input);
    }

    // ---------- Delete ----------

    public async Task<IActionResult> Delete(int id)
    {
        var record = await _vaccines.GetAsync(id);
        return record is null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _vaccines.GetAsync(id); // silindikten sonra hangi hayvana dönüleceği için
        if (record is null)
            return NotFound();

        var result = await _vaccines.DeleteAsync(id);
        if (!result.Succeeded)
            return NotFound();

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToPatient(record.PetId);
    }

    private RedirectToActionResult RedirectToPatient(int petId) =>
        RedirectToAction("Details", "Patients", new { id = petId });

    // Form modeli yalnızca aşı alanlarını taşır; başlıktaki hayvan adı ve "Vazgeç" bağlantısı için.
    private void SetPet(Pet pet)
    {
        ViewData["PetId"] = pet.Id;
        ViewData["PetName"] = pet.Name;
    }
}
