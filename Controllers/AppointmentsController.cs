using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
        await LoadFormListsAsync();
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
        if (!result.Succeeded)
            return Failure(result);

        TempData["Success"] = "Randevu talebiniz alındı. Veteriner onayladığında durumu değişecek.";
        return StatusCode(StatusCodes.Status201Created, new { redirectUrl = Url.Action(nameof(Index)) });
    }

    // ---------- Düzenleme (D14): yalnızca bekleyen randevu ----------

    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointments.GetMyAppointmentAsync(id, CurrentUserId);
        if (appointment is null)
            return NotFound();
        if (!appointment.Can(AppointmentAction.Edit))
        {
            TempData["Error"] = "Bu randevu artık düzenlenemez.";
            return RedirectToAction(nameof(Index));
        }

        await LoadFormListsAsync();
        ViewData["Editing"] = appointment;
        return View(new AppointmentInput
        {
            PetId = appointment.PetId,
            ClinicServiceId = appointment.ClinicServiceId,
            OwnerNote = appointment.OwnerNote
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentInput input)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await _appointments.UpdateAsync(id, input, CurrentUserId);
        if (!result.Succeeded)
            return Failure(result);

        TempData["Success"] = "Randevunuz güncellendi.";
        return Ok(new { redirectUrl = Url.Action(nameof(Index)) });
    }

    // Düzenleme formunun saatleri: randevunun kendi saati dolu sayılmaz. Başkasının randevusu → 404.
    public async Task<IActionResult> Slots(int id, [BindRequired] int serviceId, [BindRequired] DateOnly date)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await _appointments.GetEditAvailabilityAsync(id, serviceId, date, CurrentUserId);
        return result.Succeeded ? Ok(result.Value) : Failure(result);
    }

    // ---------- İptal (D13) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointments.CancelAsync(id, CurrentUserId);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Randevunuz iptal edildi.";
        else
            TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private async Task LoadFormListsAsync()
    {
        ViewData["Pets"] = await _pets.GetMyPetsAsync(CurrentUserId);
        ViewData["Services"] = await _catalog.GetServicesAsync(includeArchived: false);
    }

    // AJAX cevapları: servis hatası → HTTP durum kodu + açıklama.
    private ObjectResult Failure(ServiceResult result) =>
        Problem(detail: result.ErrorMessage, statusCode: result.ErrorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        });
}
