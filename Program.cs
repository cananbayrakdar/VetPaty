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

// Version1: passkey tablosu oluşturulmaz. Giriş ve roller Oturum 03'te eklenecek.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version1)
    .AddEntityFrameworkStores<ApplicationDbContext>();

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
