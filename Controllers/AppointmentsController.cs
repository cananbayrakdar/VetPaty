using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Appointments;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Üyenin "Randevularım" sayfaları (F10). Rol burada, sahiplik ve randevu kuralları AppointmentService'te.
[Authorize(Roles = AppRoles.Member)]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;
    private readonly ICatalogService _catalog;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(IAppointmentService appointments, IPetService pets,
        ICatalogService catalog, UserManager<ApplicationUser> userManager)
    {
        _appointments = appointments;
        _pets = pets;
        _catalog = catalog;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index() => View(await _appointments.GetMyAppointmentsAsync(CurrentUserId));

    // petId: hayvan sayfasındaki "Randevu al" butonundan gelir, listede o hayvan seçili açılır.
    public async Task<IActionResult> Create(int? petId)
    {
        ViewData["Pets"] = await _pets.GetMyPetsAsync(CurrentUserId);
        ViewData["Services"] = await _catalog.GetServicesAsync(includeArchived: false);
        return View(new AppointmentInput { PetId = petId });
    }

    // Form jQuery AJAX ile gönderilir, cevap JSON'dur: hata olursa sayfa yenilenmez, seçimler kaybolmaz.
    // Antiforgery token'ı form alanı yerine "RequestVerificationToken" başlığında gelir (D46).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentInput input)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState); // 400 + alan hataları

        var result = await _appointments.CreateAsync(input, CurrentUserId);
        if (result.Succeeded)
        {
            TempData["Success"] = "Randevu talebiniz alındı. Veteriner onayladığında durumu değişecek.";
            return StatusCode(StatusCodes.Status201Created, new { redirectUrl = Url.Action(nameof(Index)) });
        }

        return Problem(detail: result.ErrorMessage, statusCode: result.ErrorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        });
    }
}
