using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Dtos.ApiTokens;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Controllers;

// "Yapay Zekâ Asistanı": üye, MCP ve API istemcileri için kişisel token üretir ve iptal eder (D77).
[Authorize(Roles = AppRoles.Member)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // token'ın göründüğü sayfa tarayıcı önbelleğinde kalmasın
public class AssistantController : Controller
{
    private const string NewTokenKey = "NewToken";

    private readonly IApiTokenService _tokens;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssistantController(IApiTokenService tokens, UserManager<ApplicationUser> userManager)
    {
        _tokens = tokens;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    public Task<IActionResult> Index() => IndexViewAsync(new ApiTokenInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ApiTokenInput input)
    {
        if (!ModelState.IsValid)
            return await IndexViewAsync(input);

        var result = await _tokens.CreateAsync(input, CurrentUserId);
        // TempData okununca silinir: token yönlendirmeden sonraki sayfada bir kez görünür, yenileyince kaybolur.
        TempData[NewTokenKey] = result.Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var result = await _tokens.RevokeAsync(id, CurrentUserId);
        if (!result.Succeeded)
            return NotFound(); // başkasının token'ı da "yok" sayılır (D17)

        TempData["Success"] = "Token iptal edildi. Artık bu token ile bağlanılamaz.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> IndexViewAsync(ApiTokenInput input)
    {
        ViewData["Tokens"] = await _tokens.GetMyTokensAsync(CurrentUserId);
        ViewData[NewTokenKey] = TempData[NewTokenKey];
        return View(nameof(Index), input);
    }
}
