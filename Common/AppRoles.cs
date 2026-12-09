namespace VetPaty.Common;

// Rol adları tek yerde: [Authorize(Roles = AppRoles.Admin)] gibi kullanılır,
// yazım hatası derleme sırasında yakalanır (D3, S7).
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veterinarian";
    public const string Member = "Member";
}
