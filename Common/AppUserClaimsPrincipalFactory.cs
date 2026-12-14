using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetPaty.Models.Entities;

namespace VetPaty.Common;

// Giriş yapılınca Identity, kullanıcıdan bir ClaimsPrincipal üretir ve onu cookie'ye yazar.
// Varsayılan fabrika Id, UserName ve rolleri ekler; biz ad soyadı da ekliyoruz.
// Böylece navbar her sayfada veritabanına gitmeden User.FindFirst(AppClaims.FullName) ile okur.
public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public AppUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user); // Id, UserName, roller
        identity.AddClaim(new Claim(AppClaims.FullName, $"{user.FirstName} {user.LastName}"));
        return identity;
    }
}

public static class AppClaims
{
    public const string FullName = "FullName";
}
