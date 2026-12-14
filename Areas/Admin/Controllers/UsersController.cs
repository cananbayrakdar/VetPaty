using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Areas.Admin.Controllers;

// Kullanıcı yönetimi (A7): liste + arama + rol filtresi, kilitleme/açma.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly IUserAdminService _users;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(IUserAdminService users, UserManager<ApplicationUser> userManager)
    {
        _users = users;
        _userManager = userManager;
    }

    // GET /Admin/Users?search=ayşe&role=Member : filtreler query string ile gelir, sayfa paylaşılabilir/yenilenebilir.
    public async Task<IActionResult> Index(string? search, string? role)
    {
        ViewData["Search"] = search;
        ViewData["Role"] = role;
        ViewData["CurrentUserId"] = _userManager.GetUserId(User);
        return View(await _users.GetUsersAsync(search, role));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(string id, string? search, string? role)
    {
        // Giriş yapan Admin'in kimliği cookie'den alınıp servise parametre olarak verilir (D19).
        var result = await _users.LockAsync(id, _userManager.GetUserId(User)!);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Hesap kilitlendi.";
        else
            TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Index), new { search, role });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id, string? search, string? role)
    {
        var result = await _users.UnlockAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Hesabın kilidi açıldı.";
        else
            TempData["Error"] = result.ErrorMessage;
        return RedirectToAction(nameof(Index), new { search, role });
    }
}
