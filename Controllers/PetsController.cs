using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Pets;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Üyenin "Hayvanlarım" sayfaları (F7). Rol kontrolü burada, sahiplik kontrolü PetService'te (D18).
[Authorize(Roles = AppRoles.Member)]
public class PetsController : Controller
{
    // Fotoğraf 2 MB'a kadar; istek bunun biraz üstünde kesilir (form alanları + dosya). Büyük dosya sunucuya hiç alınmaz.
    private const long MaxRequestBytes = 3 * 1024 * 1024;

    private readonly IPetService _pets;
    private readonly IVaccineService _vaccines;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(IPetService pets, IVaccineService vaccines, UserManager<ApplicationUser> userManager)
    {
        _pets = pets;
        _vaccines = vaccines;
        _userManager = userManager;
    }

    // Giriş yapan üyenin Id'si cookie'deki kimlikten; formdan veya URL'den asla alınmaz.
    private string CurrentUserId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        ViewData["VaccineAlerts"] = await _vaccines.GetMyDueAlertsAsync(CurrentUserId);
        return View(await _pets.GetMyPetsAsync(CurrentUserId));
    }

    // Başkasının hayvanının Id'si yazılırsa servis null döner → 404 (D17: kaydın varlığı bile sızmaz).
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _pets.GetMyPetAsync(id, CurrentUserId);
        if (pet is null)
            return NotFound();

        ViewData["Vaccines"] = await _vaccines.GetMyPetVaccinesAsync(id, CurrentUserId);
        return View(pet);
    }

    // ---------- Create ----------

    public async Task<IActionResult> Create()
    {
        await LoadBreedsAsync();
        return View(new PetInput { BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Create(PetInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _pets.CreateAsync(input, CurrentUserId);
            if (result.Succeeded)
            {
                TempData["Success"] = $"{input.Name.Trim()} kaydedildi.";
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }
        await LoadBreedsAsync();
        return View(input);
    }

    // ---------- Edit ----------

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _pets.GetMyPetAsync(id, CurrentUserId);
        if (pet is null)
            return NotFound();

        await LoadBreedsAsync();
        ViewData["PhotoPath"] = pet.PhotoPath;
        return View(PetInput.FromEntity(pet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Edit(int id, PetInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _pets.UpdateAsync(id, input, CurrentUserId);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Bilgiler güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }
        var pet = await _pets.GetMyPetAsync(id, CurrentUserId);
        if (pet is null)
            return NotFound();
        await LoadBreedsAsync();
        ViewData["PhotoPath"] = pet.PhotoPath;
        return View(input);
    }

    // ---------- Delete ----------

    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _pets.GetMyPetAsync(id, CurrentUserId);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _pets.DeleteAsync(id, CurrentUserId);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = result.Value == DeleteOutcome.Archived
            ? "Hayvanınız listeden kaldırıldı. Sağlık geçmişi (aşı ve muayene kayıtları) klinikte saklanmaya devam eder."
            : "Hayvanınız silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Irk listesi: bağımlı dropdown için tüm ırklar sayfaya türleriyle birlikte gönderilir, jQuery türe göre süzer.
    private async Task LoadBreedsAsync() => ViewData["Breeds"] = await _pets.GetBreedsAsync();
}
