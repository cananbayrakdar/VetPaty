using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.ApiTokens;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

public class ApiTokenService : IApiTokenService
{
    private const string Prefix = "vp_";

    private readonly ApplicationDbContext _db;

    public ApiTokenService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<ApiTokenListItem>> GetMyTokensAsync(string userId) =>
        _db.ApiTokens
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new ApiTokenListItem(t.Id, t.Name, t.CreatedAt, t.LastUsedAt, t.RevokedAt))
            .ToListAsync();

    public async Task<ServiceResult<string>> CreateAsync(ApiTokenInput input, string userId)
    {
        // 32 rastgele bayt: tahmin edilemez. Veritabanına kendisi değil SHA-256 özeti yazılır;
        // veritabanını gören biri token'ı geri üretemez.
        var rawToken = Prefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        _db.ApiTokens.Add(new ApiToken
        {
            UserId = userId,
            Name = input.Name.Trim(),
            TokenHash = Hash(rawToken),
            CreatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();
        return ServiceResult<string>.Success(rawToken);
    }

    public async Task<ServiceResult> RevokeAsync(int id, string userId)
    {
        var token = await _db.ApiTokens.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (token is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Token bulunamadı.");

        token.RevokedAt ??= DateTime.Now; // silinmez: ne zaman iptal edildiği listede kalır
        await _db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ApplicationUser?> FindUserAsync(string rawToken)
    {
        var hash = Hash(rawToken);
        var token = await _db.ApiTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null);

        // Admin'in kilitlediği üyenin token'ı da çalışmaz.
        if (token is null || token.User.LockoutEnd > DateTimeOffset.UtcNow)
            return null;

        token.LastUsedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return token.User;
    }

    private static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
