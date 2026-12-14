using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;
using VetPaty.Models.Entities;
using VetPaty.Models.ViewModels.Account;

namespace VetPaty.Controllers;

// Kendi AccountController'ımız (D4): Identity'nin hazır UI'ı yerine yalnızca ihtiyacımız olan 4 işlem.
// UserManager kullanıcı oluşturur, SignInManager parola kontrolü ve cookie işini yapar; ikisi de DI ile gelir.
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ---------- Kayıt ----------

    [HttpGet]
    public IActionResult Register()
    {
        if (_signInManager.IsSignedIn(User))
            return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (_signInManager.IsSignedIn(User))
            return RedirectToAction("Index", "Home");

        // İstemci validation'ı atlatılmış olabilir: sunucu her zaman yeniden kontrol eder (S6).
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email, // giriş e-postayla yapılır
            Email = model.Email,
            EmailConfirmed = true,  // e-posta onayı kullanılmıyor
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim()
        };

        // Parola burada hash'lenir; parola kuralları ve aynı e-posta kontrolü burada çalışır.
        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
            result = await _userManager.AddToRoleAsync(user, AppRoles.Member); // kayıt olan herkes Üye

        if (!result.Succeeded)
        {
            // Identity hataları (Türkçe) formun üstündeki özet alanında gösterilir.
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Hoş geldiniz, {user.FirstName}! Hesabınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    // ---------- Giriş ----------

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (_signInManager.IsSignedIn(User))
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        // lockoutOnFailure: true → art arda 5 yanlış parolada hesap 5 dakika kilitlenir (Program.cs).
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Açık yönlendirme (open redirect) saldırısına karşı: yalnızca kendi sitemizdeki adrese dön.
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            // İki tür kilit var: 5 hatalı denemenin 5 dakikalık kilidi ve Admin'in süresiz kilidi
            // (kullanıcı yönetimi veya arşivlenen veteriner, LockoutEnd = MaxValue). Mesaj buna göre seçilir.
            var user = await _userManager.FindByEmailAsync(model.Email);
            var lockedByAdmin = user?.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1);
            ModelState.AddModelError(string.Empty, lockedByAdmin
                ? "Hesabınız klinik yönetimi tarafından kapatıldı. Bilgi için klinikle iletişime geçin."
                : "Çok sayıda hatalı deneme yapıldı. Hesabınız 5 dakika kilitlendi, daha sonra tekrar deneyin.");
        }
        else
            // Hangisinin yanlış olduğunu söylemiyoruz: e-postanın kayıtlı olup olmadığı sızmasın.
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");

        return View(model);
    }

    // ---------- Çıkış ----------

    // POST + antiforgery: başka bir sitedeki <img src=".../Logout"> kullanıcıyı çıkış yaptıramaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Yetkisiz erişim ----------

    // Giriş yapmış ama rolü yetmeyen kullanıcı buraya yönlendirilir (Program.cs → AccessDeniedPath).
    [HttpGet]
    public IActionResult AccessDenied() => View();
}
