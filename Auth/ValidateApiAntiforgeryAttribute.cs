using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace VetPaty.Auth;

// API'nin yazan uçları için CSRF koruması (D46). Tarayıcı cookie'yi her isteğe kendiliğinden ekler, bu yüzden
// cookie ile gelen istekte "RequestVerificationToken" başlığı aranır. Bearer token'ı tarayıcı kendiliğinden
// eklemez; başka bir site kullanıcı adına gönderemez, bu yüzden o istekler muaftır.
[AttributeUsage(AttributeTargets.Method)]
public class ValidateApiAntiforgeryAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (ApiTokenAuthenticationHandler.HasBearer(http.Request))
            return;

        var antiforgery = http.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(http))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Antiforgery token eksik veya geçersiz.",
                Detail = "Cookie ile gönderilen isteklerde RequestVerificationToken başlığı gerekir."
            }) { StatusCode = StatusCodes.Status400BadRequest };
        }
    }
}
