using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Appointments;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Controllers;

// Personelin randevu ekranları (F9, F13). Admin tüm randevuları, veteriner yalnızca kendininkileri görür ve yönetir.
// İki rol aynı ekranı kullandığı için area dışında tek controller (D98). Durum ve sahiplik kuralları serviste.
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Veterinarian)]
public class ClinicAppointmentsController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly IVeterinarianService _vets;
    private readonly UserManager<ApplicationUser> _userManager;

    public ClinicAppointmentsController(IAppointmentService appointments, IVeterinarianService vets,
        UserManager<ApplicationUser> userManager)
    {
        _appointments = appointments;
        _vets = vets;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    public async Task<IActionResult> Index(AppointmentFilter filter)
    {
        ViewData["Filter"] = filter;
        if (IsAdmin)
            ViewData["Vets"] = await _vets.GetAllAsync();
        return View(await _appointments.GetForStaffAsync(filter, CurrentUserId, IsAdmin));
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetForStaffAsync(id, CurrentUserId, IsAdmin);
        return appointment is null ? NotFound() : View(appointment);
    }

    // ---------- Durum işlemleri ----------
    // seenStart formdaki gizli alandan gelir; gelmezse varsayılan değer hiçbir randevuyla eşleşmez ve işlem reddedilir.

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, DateTime seenStart, string? returnUrl) =>
        Finish(await _appointments.ApproveAsync(id, seenStart, CurrentUserId, IsAdmin), id, "Randevu onaylandı.", returnUrl);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, DateTime seenStart, AppointmentReasonInput input)
    {
        if (!ModelState.IsValid)
            return await DetailsWithErrorsAsync(id);
        return Finish(await _appointments.RejectAsync(id, seenStart, input, CurrentUserId, IsAdmin), id, "Randevu reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)] // sınıftaki role ek olarak: yalnızca Admin
    public async Task<IActionResult> Cancel(int id, AppointmentReasonInput input)
    {
        if (!ModelState.IsValid)
            return await DetailsWithErrorsAsync(id);
        return Finish(await _appointments.CancelByAdminAsync(id, input), id, "Randevu iptal edildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, DateTime seenStart) =>
        Finish(await _appointments.CompleteAsync(id, seenStart, CurrentUserId, IsAdmin), id,
            "Randevu tamamlandı. Şimdi muayene notunu yazabilirsiniz.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int id, ExaminationNoteInput input)
    {
        if (!ModelState.IsValid)
            return await DetailsWithErrorsAsync(id);
        return Finish(await _appointments.SaveNoteAsync(id, input, CurrentUserId, IsAdmin), id, "Muayene notu kaydedildi.");
    }

    // ---------- Silme (D13) ----------

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointments.GetForStaffAsync(id, CurrentUserId, IsAdmin);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointments.DeleteAsync(id);
        if (!result.Succeeded)
            return Finish(result, id, "");

        TempData["Success"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Ortak sonuç ----------

    private IActionResult Finish(ServiceResult result, int id, string successMessage, string? returnUrl = null)
    {
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.ErrorMessage;

        // Yalnızca site içi adrese dönülür (open redirect koruması).
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Details), new { id });
    }

    // Hatalı form: sayfa yönlendirmesiz çizilir, yazılan metin ve alan hataları ModelState'ten gelir.
    private async Task<IActionResult> DetailsWithErrorsAsync(int id)
    {
        var appointment = await _appointments.GetForStaffAsync(id, CurrentUserId, IsAdmin);
        return appointment is null ? NotFound() : View(nameof(Details), appointment);
    }
}
