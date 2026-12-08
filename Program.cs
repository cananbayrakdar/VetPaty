using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetPaty.Data;
using VetPaty.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Version1: passkey tablosu oluşturulmaz (D64). Parola kuralları varsayılan kalır (D6).
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
        options.SignIn.RequireConfirmedAccount = false; // e-posta onayı yok
    })
    .AddEntityFrameworkStores<ApplicationDbContext>();

// AddIdentity'den sonra gelmeli: onun cookie ayarlarının üzerine yazar.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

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

app.UseRouting();

app.UseAuthentication(); // Kim? Cookie'den HttpContext.User'ı doldurur.
app.UseAuthorization();  // Girebilir mi? [Authorize] kurallarını uygular.

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
