using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Auth;

// "Authorization: Bearer vp_..." başlığını okuyup kullanıcıyı tanıyan kimlik doğrulama şeması (D27).
// Tarayıcı cookie ile, dış istemciler (API, MCP) bu token ile tanınır. Başarısızsa framework 401 döner.
public class ApiTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiToken";
    private const string Prefix = "Bearer ";

    private readonly IApiTokenService _tokens;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _principalFactory;

    public ApiTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        IApiTokenService tokens, IUserClaimsPrincipalFactory<ApplicationUser> principalFactory)
        : base(options, logger, encoder)
    {
        _tokens = tokens;
        _principalFactory = principalFactory;
    }

    public static bool HasBearer(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!HasBearer(Request))
            return AuthenticateResult.NoResult();

        var rawToken = Request.Headers.Authorization.ToString()[Prefix.Length..].Trim();
        var user = await _tokens.FindUserAsync(rawToken);
        if (user is null)
            return AuthenticateResult.Fail("Token geçersiz veya iptal edilmiş.");

        // Girişte cookie'ye yazılan bilgilerin aynısı: kullanıcı Id'si ve rolleri.
        var principal = await _principalFactory.CreateAsync(user);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer";
        return base.HandleChallengeAsync(properties); // 401
    }
}
