using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.Veterinarians;
using VetPaty.Models.ViewModels;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// Veteriner tam CRUD (F3), uzmanlık/hizmet eşleme (F4), haftalık mesai (F5), izinler (Ö4).
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vets;
    private readonly ICatalogService _catalog;

    public VeterinariansController(IVeterinarianService vets, ICatalogService catalog)
    {
        _vets = vets;
        _catalog = catalog;
    }

    public async Task<IActionResult> Index() => View(await _vets.GetAllAsync());

    // ---------- Create ----------

    public async Task<IActionResult> Create()
    {
        await LoadOptionsAsync();
        return View(new VeterinarianCreateInput());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vets.CreateAsync(input);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Dr. {input.FirstName.Trim()} {input.LastName.Trim()} eklendi. Şimdi haftalık mesaisini girin.";
                return RedirectToAction(nameof(Schedule), new { id = result.Value });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }
        await LoadOptionsAsync();
        return View(input);
    }

    // ---------- Edit ----------

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vets.GetAsync(id);
        if (vet is null)
            return NotFound();

        await LoadOptionsAsync(vet.ClinicServices.Where(s => !s.IsActive).Select(s => (s.Id, s.Name)));
        ViewData["IsActive"] = vet.IsActive;
        return View(VeterinarianInput.FromEntity(vet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vets.UpdateAsync(id, input);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Veteriner bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }
        await LoadOptionsAsync();
        return View(input);
    }

    // ---------- Delete / Reactivate ----------

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _vets.GetAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vets.DeleteAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (!result.Succeeded)
            TempData["Error"] = result.ErrorMessage;
        else if (result.Value == DeleteOutcome.Archived)
            TempData["Success"] = "Veterinerin geçmiş kayıtları olduğu için silinmedi, arşivlendi. Hesabı kilitlendi; randevu listelerinde görünmeyecek.";
        else
            TempData["Success"] = "Veteriner ve hesabı silindi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        var result = await _vets.ReactivateAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Veteriner yeniden aktif, hesabının kilidi açıldı.";
        else
            TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Mesai ve izinler ----------

    public async Task<IActionResult> Schedule(int id)
    {
        var vet = await _vets.GetAsync(id);
        return vet is null ? NotFound() : View(new VetScheduleViewModel { Veterinarian = vet });
    }

    // [Bind(Prefix)]: sayfadaki iki formdan yalnızca "NewAvailability." önekli alanları bu modele bağlar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int id, [Bind(Prefix = nameof(VetScheduleViewModel.NewAvailability))] AvailabilityInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vets.AddAvailabilityAsync(id, input);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Mesai eklendi.";
                return RedirectToAction(nameof(Schedule), new { id });
            }
            ModelState.AddModelError(nameof(VetScheduleViewModel.NewAvailability), result.ErrorMessage!);
        }
        return await ScheduleWithErrorsAsync(id, newAvailability: input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int availabilityId)
    {
        var result = await _vets.DeleteAvailabilityAsync(id, availabilityId);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Mesai silindi.";
        else
            TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Schedule), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimeOff(int id, [Bind(Prefix = nameof(VetScheduleViewModel.NewTimeOff))] TimeOffInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vets.AddTimeOffAsync(id, input);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "İzin eklendi.";
                return RedirectToAction(nameof(Schedule), new { id });
            }
            ModelState.AddModelError(nameof(VetScheduleViewModel.NewTimeOff), result.ErrorMessage!);
        }
        return await ScheduleWithErrorsAsync(id, newTimeOff: input);
    }

    public async Task<IActionResult> EditTimeOff(int id, int timeOffId)
    {
        var vet = await _vets.GetAsync(id);
        var timeOff = vet?.TimeOffs.FirstOrDefault(t => t.Id == timeOffId);
        if (timeOff is null)
            return NotFound();

        ViewData["VetName"] = $"Dr. {vet!.User.FirstName} {vet.User.LastName}";
        return View(new TimeOffInput { StartDateTime = timeOff.StartDateTime, EndDateTime = timeOff.EndDateTime, Reason = timeOff.Reason });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTimeOff(int id, int timeOffId, TimeOffInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vets.UpdateTimeOffAsync(id, timeOffId, input);
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "İzin güncellendi.";
                return RedirectToAction(nameof(Schedule), new { id });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }
        var vet = await _vets.GetAsync(id);
        if (vet is null)
            return NotFound();
        ViewData["VetName"] = $"Dr. {vet.User.FirstName} {vet.User.LastName}";
        return View(input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTimeOff(int id, int timeOffId)
    {
        var result = await _vets.DeleteTimeOffAsync(id, timeOffId);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        TempData["Success"] = "İzin silindi.";
        return RedirectToAction(nameof(Schedule), new { id });
    }

    // ---------- Yardımcılar ----------

    // Checkbox listelerinin seçenekleri: tüm uzmanlıklar ve aktif hizmetler (+ veterinere atanmış arşivdeki hizmetler).
    private async Task LoadOptionsAsync(IEnumerable<(int Id, string Name)>? archivedServices = null)
    {
        ViewData["Specialties"] = (await _catalog.GetSpecialtiesAsync()).Select(s => (s.Id, s.Name)).ToList();
        var services = (await _catalog.GetServicesAsync(includeArchived: false)).Select(s => (s.Id, s.Name)).ToList();
        if (archivedServices is not null)
            services.AddRange(archivedServices.Select(s => (s.Id, s.Name + " (arşivde)")));
        ViewData["Services"] = services;
    }

    // Form hatası varsa sayfayı yeniden çiz: hatalı form doldurulmuş hâliyle, diğeri boş.
    private async Task<IActionResult> ScheduleWithErrorsAsync(int id, AvailabilityInput? newAvailability = null, TimeOffInput? newTimeOff = null)
    {
        var vet = await _vets.GetAsync(id);
        if (vet is null)
            return NotFound();
        return View(nameof(Schedule), new VetScheduleViewModel
        {
            Veterinarian = vet,
            NewAvailability = newAvailability ?? new AvailabilityInput(),
            NewTimeOff = newTimeOff ?? new TimeOffInput()
        });
    }
}
