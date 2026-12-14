using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Users;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

public class UserAdminService : IUserAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserAdminService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // LINQ filtreleme: arama (ad, soyad, e-posta) ve rol. Roller her kullanıcı için alt sorguyla
    // (AspNetUserRoles + AspNetRoles) tek SQL sorgusunda getirilir; kullanıcı başına ayrı sorgu atılmaz.
    public async Task<List<UserListItem>> GetUsersAsync(string? search, string? role)
    {
        var query = _db.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => u.FirstName.Contains(s) || u.LastName.Contains(s) || u.Email!.Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id
                                     && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));

        var rows = await query
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new
            {
                u.Id, u.FirstName, u.LastName, u.Email, u.LockoutEnd,
                Roles = (from ur in _db.UserRoles
                         join r in _db.Roles on ur.RoleId equals r.Id
                         where ur.UserId == u.Id
                         select r.Name).ToList()
            })
            .ToListAsync();

        var now = DateTimeOffset.UtcNow; // Identity LockoutEnd'i UTC tutar
        return rows.Select(r => new UserListItem(
            r.Id, $"{r.FirstName} {r.LastName}", r.Email ?? "", r.Roles!,
            r.LockoutEnd > now, r.LockoutEnd)).ToList();
    }

    public async Task<ServiceResult> LockAsync(string userId, string currentUserId)
    {
        if (userId == currentUserId)
            return ServiceResult.Fail(ServiceErrorType.Validation, "Kendi hesabınızı kilitleyemezsiniz.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Kullanıcı bulunamadı.");

        // Süresiz kilit: yeni giriş yapılamaz. Security stamp değişince açık oturumu da
        // bir sonraki doğrulamada (Program.cs: 1 dakika) sonlanır.
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        await _userManager.UpdateSecurityStampAsync(user);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UnlockAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Kullanıcı bulunamadı.");

        // Arşivdeki veterinerin kilidi buradan açılmaz; açılırsa arşivdeki biri sisteme girebilirdi.
        if (await _db.Veterinarians.AnyAsync(v => v.UserId == userId && !v.IsActive))
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Bu hesap arşivdeki bir veterinere ait. Kilidi açmak için Veterinerler sayfasından aktifleştirin.");

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user); // 5 hatalı deneme sayacı sıfırlanır
        return ServiceResult.Success();
    }
}
