using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using Scalar.AspNetCore;
using VetPaty.Auth;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Data.Seed;
using VetPaty.Mcp;
using VetPaty.Models.Entities;
using VetPaty.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
    TurkishModelBindingMessages.Apply(options.ModelBindingMessageProvider));

// Servis katmanı (S9). Scoped: her HTTP isteği kendi örneğini alır, DbContext ile aynı ömür.
// Controller "ICatalogService" ister, DI konteyneri CatalogService verir.
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IClinicSettingsService, ClinicSettingsService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IPetPhotoStorage, PetPhotoStorage>();
builder.Services.AddScoped<IVaccineService, VaccineService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Version1: passkey tablosu oluşturulmaz (D64). Parola kuralları varsayılan kalır (D6).
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
        options.SignIn.RequireConfirmedAccount = false; // e-posta onayı yok

        // Kaba kuvvet (brute force) koruması. Değerler Identity varsayılanı; görünür olsun diye açık yazıldı.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>()            // Türkçe hata mesajları
    .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>();   // cookie'ye ad soyad claim'i

// AddIdentity'den sonra gelmeli: onun cookie ayarlarının üzerine yazar.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // /api altında sayfaya yönlendirme (302) yerine durum kodu döner (D45): giriş yok → 401, rol yetmiyor → 403.
    // Diğer adreslerde Identity'nin varsayılan davranışı (Login / AccessDenied sayfası) sürer.
    var redirectToLogin = options.Events.OnRedirectToLogin;
    var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;
    options.Events.OnRedirectToLogin = context =>
        StatusForApi(context, StatusCodes.Status401Unauthorized) ?? redirectToLogin(context);
    options.Events.OnRedirectToAccessDenied = context =>
        StatusForApi(context, StatusCodes.Status403Forbidden) ?? redirectToAccessDenied(context);

    static Task? StatusForApi(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
            return null;
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
});

// İki kimlik yöntemi: tarayıcı cookie, dış istemci Bearer token (D27). Varsayılan şema kendisi doğrulama yapmaz;
// isteğe bakıp doğru olana yönlendirir: /api altında Bearer başlığı varsa token, diğer her şeyde cookie.
const string cookieOrToken = "CookieOrToken";
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = cookieOrToken;
        options.DefaultChallengeScheme = cookieOrToken;
    })
    .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationHandler>(ApiTokenAuthenticationHandler.SchemeName, null)
    .AddPolicyScheme(cookieOrToken, null, options =>
        options.ForwardDefaultSelector = context =>
            context.Request.Path.StartsWithSegments("/api") && ApiTokenAuthenticationHandler.HasBearer(context.Request)
                ? ApiTokenAuthenticationHandler.SchemeName
                : IdentityConstants.ApplicationScheme);

// MCP (F15): /mcp ucuna yalnızca token şeması girebilir, cookie ile girilemez (S10, D47).
const string mcpPolicy = "McpToken";
builder.Services.AddAuthorization(options => options.AddPolicy(mcpPolicy, policy => policy
    .AddAuthenticationSchemes(ApiTokenAuthenticationHandler.SchemeName)
    .RequireRole(AppRoles.Member)));

// Araçlar giriş yapan kullanıcıyı buradan okur. Stateless: sunucu oturum tutmaz, her istek kendi token'ıyla gelir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VetPatyTools>(new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) // cevapta "\u0131" yerine "ı"
    });

// OpenAPI belgesi; Scalar deneme sayfası bunu okur (D72).
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());

// Cookie her 1 dakikada bir veritabanıyla doğrulanır (varsayılan 30 dk). Kilitlenen veya arşivlenen
// kullanıcının açık oturumu en geç 1 dakikada sonlanır; ad/rol değişikliği de bu sürede navbar'a yansır.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// tr-TR request localization (D49): sayılar "4,5", tarihler "01.12.2026" biçiminde işlenir.
var trCulture = new CultureInfo("tr-TR");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(trCulture);
    options.SupportedCultures = new[] { trCulture };   // sayı ve tarih biçimi
    options.SupportedUICultures = new[] { trCulture }; // arayüz metinleri
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Kültürü kullanan her şeyden (model binding, view) önce çalışmalı.
app.UseRequestLocalization();

// MapStaticAssets yalnızca derleme anında var olan dosyaları sunar; çalışırken yüklenen hayvan
// fotoğrafları (wwwroot/uploads, gitignore'da) için klasik statik dosya middleware'i gerekir.
app.UseStaticFiles();

// Gövdesiz hata cevaplarında (ör. NotFound()) tarayıcının boş sayfası yerine kendi sayfamız çizilir: istek aynı durum
// koduyla /Home/HttpStatus'ta yeniden çalışır. /api ve /mcp hariç: oradaki istemciler HTML değil yalnızca kod veya JSON bekler.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/mcp"),
    pages => pages.UseStatusCodePagesWithReExecute("/Home/HttpStatus"));

app.UseRouting();

app.UseAuthentication(); // Kim? Cookie'den HttpContext.User'ı doldurur.
app.UseAuthorization();  // Girebilir mi? [Authorize] kurallarını uygular.

app.MapStaticAssets();

// API deneme sayfası: /scalar. Yalnızca geliştirme ortamında (D48).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("VetPaty API").DisableDefaultFonts());
}

app.MapMcp("/mcp").RequireAuthorization(mcpPolicy);
// Stateless sunucu yalnızca POST kabul eder; MCP istemcisi GET ve DELETE'e 405 bekler. Bu satır olmazsa istek
// aşağıdaki varsayılan MVC rotasına düşüp 404 döner ve bazı istemciler bağlantıyı kopmuş sayar.
app.MapMethods("/mcp", [HttpMethods.Get, HttpMethods.Delete], () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed))
    .RequireAuthorization(mcpPolicy)
    .ExcludeFromDescription(); // OpenAPI belgesinde görünmesin

// Area rotası önce gelmeli: /Admin → Areas/Admin, DashboardController.Index.
// {area:exists} yalnızca gerçekten var olan area adlarıyla eşleşir.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Seed: roller her açılışta kontrol edilir; kullanıcılar yalnızca hiç kullanıcı yoksa eklenir.
// DbContext scoped bir servis: istek dışında kullanmak için elle bir scope açıyoruz.
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
