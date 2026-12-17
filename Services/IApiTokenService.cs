using VetPaty.Common;
using VetPaty.Dtos.ApiTokens;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

// Kişisel erişim token'ları (Ö8, D27, D77): REST API ve MCP istemcileri üyeyi bununla tanır.
public interface IApiTokenService
{
    Task<List<ApiTokenListItem>> GetMyTokensAsync(string userId);
    Task<ServiceResult<string>> CreateAsync(ApiTokenInput input, string userId); // dönen değer: yalnızca bir kez gösterilecek token
    Task<ServiceResult> RevokeAsync(int id, string userId);

    // Kimlik doğrulama: token geçerliyse sahibi, değilse null.
    Task<ApplicationUser?> FindUserAsync(string rawToken);
}
