namespace VetPaty.Dtos.Users;

// Admin kullanıcı yönetimi listesi (A7). Parola hash'i, security stamp gibi alanlar taşınmaz.
public record UserListItem(
    string Id, string FullName, string Email, List<string> Roles, bool IsLocked, DateTimeOffset? LockoutEnd);
