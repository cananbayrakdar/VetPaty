using VetPaty.Common;
using VetPaty.Dtos.Users;

namespace VetPaty.Services;

// Admin kullanıcı yönetimi (A7): liste, roller, hesap kilitleme/açma. Tam CRUD yok:
// kullanıcılar kendileri kayıt olur, veteriner hesapları Veterinerler sayfasından yönetilir.
public interface IUserAdminService
{
    Task<List<UserListItem>> GetUsersAsync(string? search, string? role);
    Task<ServiceResult> LockAsync(string userId, string currentUserId);
    Task<ServiceResult> UnlockAsync(string userId);
}
