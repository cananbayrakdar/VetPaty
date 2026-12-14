using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Seed;

// Kullanıcıya bağlı başlangıç verileri: roller, admin, demo veterinerler ve demo üye (D63).
// Referans veriler (hizmet, uzmanlık, ırk...) HasData ile migration'dan gelir.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Roller: her biri yoksa oluşturulur (tekrar çalıştırmak güvenli).
        foreach (var role in new[] { AppRoles.Admin, AppRoles.Veterinarian, AppRoles.Member })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Hiç kullanıcı varsa seed daha önce yapılmıştır: dokunma.
        if (await userManager.Users.AnyAsync())
            return;

        // UserManager aynı scoped DbContext'i kullandığı için transaction'a o da dahil olur.
        // Bir adım bile başarısız olursa hiçbir kullanıcı yazılmaz.
        await using var transaction = await context.Database.BeginTransactionAsync();

        // Admin: "sau" varsayılan parola kurallarına takılır. Kuralları gevşetmek yerine
        // parolayı kendimiz hash'leyip parolasız CreateAsync çağırıyoruz; validator çalışmaz (D6).
        var admin = NewUser("b241200070@sakarya.edu.tr", "Canan", "Bayrakdar");
        admin.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(admin, "sau");
        await CreateUserAsync(userManager, admin, password: null, AppRoles.Admin);

        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        // Mesailer bilerek farklı: randevu ekranında her veterinerin farklı günleri olduğu görülsün (F5).
        await CreateVetAsync(context, userManager, "elif@vetpaty.example", "Elif", "Yılmaz",
            "İç hastalıkları ve koruyucu hekimlik üzerine çalışır; aşı takvimi ve check-up muayenelerini yürütür.",
            specialtyIds: [1, 5], serviceIds: [1, 2, 3, 5],
            FullDays(weekdays));

        await CreateVetAsync(context, userManager, "mert@vetpaty.example", "Mert", "Kaya",
            "Yumuşak doku cerrahisi ve ortopedi alanında deneyimlidir; ameliyat öncesi ultrason değerlendirmesi yapar.",
            specialtyIds: [2, 3], serviceIds: [1, 4, 6],
            FullDays([DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]));

        await CreateVetAsync(context, userManager, "zeynep@vetpaty.example", "Zeynep", "Demir",
            "Kuş, tavşan ve diğer egzotik hayvanlarla ilgilenir; deri hastalıklarının tanı ve tedavisini yapar.",
            specialtyIds: [6, 4], serviceIds: [1, 2, 3, 4],
            [.. FullDays([DayOfWeek.Tuesday, DayOfWeek.Thursday]),
             Slot(DayOfWeek.Saturday, 10, 14)]);

        var member = NewUser("uye@vetpaty.example", "Ayşe", "Çelik");
        await CreateUserAsync(userManager, member, "DemoUye123!", AppRoles.Member);

        await transaction.CommitAsync();
    }

    private static async Task CreateVetAsync(
        ApplicationDbContext context, UserManager<ApplicationUser> userManager,
        string email, string firstName, string lastName, string bio,
        int[] specialtyIds, int[] serviceIds, List<VetAvailability> availabilities)
    {
        var user = NewUser(email, firstName, lastName);
        await CreateUserAsync(userManager, user, "Veteriner123!", AppRoles.Veterinarian);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            Bio = bio,
            // Var olan (HasData ile gelen) kayıtlar listeye eklenir; EF yalnızca ara tabloya satır yazar.
            Specialties = await context.Specialties.Where(s => specialtyIds.Contains(s.Id)).ToListAsync(),
            ClinicServices = await context.ClinicServices.Where(s => serviceIds.Contains(s.Id)).ToListAsync(),
            Availabilities = availabilities
        };
        context.Veterinarians.Add(vet);
        await context.SaveChangesAsync();
    }

    // Tam gün = öğle arasıyla bölünmüş iki aralık: 09–12 ve 13–18.
    private static List<VetAvailability> FullDays(DayOfWeek[] days) =>
        days.SelectMany(d => new[] { Slot(d, 9, 12), Slot(d, 13, 18) }).ToList();

    private static VetAvailability Slot(DayOfWeek day, int startHour, int endHour) =>
        new() { DayOfWeek = day, StartTime = new TimeOnly(startHour, 0), EndTime = new TimeOnly(endHour, 0) };

    // Giriş e-postayla yapılır: UserName = Email. E-posta onayı kullanılmıyor.
    private static ApplicationUser NewUser(string email, string firstName, string lastName) => new()
    {
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        FirstName = firstName,
        LastName = lastName
    };

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager, ApplicationUser user, string? password, string role)
    {
        var result = password is null
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            result = await userManager.AddToRoleAsync(user, role);

        // Seed hatası bir programlama hatasıdır: exception transaction'ı geri alır (using ile Dispose → rollback).
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Seed kullanıcısı oluşturulamadı ({user.Email}): " +
                string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}
