using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using VetPaty.Data;

namespace VetPaty.Services;

// SQL Server uygulama kilitleri (D22, D104, D110): tabloyu değil, yalnızca verilen adı kilitler.
//
// SIRA HER YERDE AYNI: randevu → hayvan → veteriner → hizmet. Bir işlem hepsini almak zorunda değildir ama
// aldıklarını bu sırayla alır; böylece iki işlem birbirini bekleyip kilitlenemez (deadlock).
// Kilitler transaction açıldıktan sonra, kontrol ve kayıttan ÖNCE alınır. Commit veya rollback hepsini bırakır.
public static class AppointmentLocks
{
    public const string BusyMessage = "Sistem şu an yoğun. Lütfen tekrar deneyin.";
    private const int TimeoutMs = 5000;

    public static Task<bool> LockAppointmentAsync(this ApplicationDbContext db, int id) => AcquireAsync(db, $"appt-{id}", "Exclusive");
    public static Task<bool> LockPetAsync(this ApplicationDbContext db, int id) => AcquireAsync(db, $"pet-{id}", "Exclusive");
    public static Task<bool> LockVetAsync(this ApplicationDbContext db, int id) => AcquireAsync(db, $"vet-{id}", "Exclusive");

    // Shared: randevu kayıtları aynı hizmeti aynı anda kullanabilir, birbirini bekletmez.
    public static Task<bool> LockServiceForBookingAsync(this ApplicationDbContext db, int id) => AcquireAsync(db, $"service-{id}", "Shared");

    // Exclusive: hizmet arşivlenirken o hizmetle süren randevu kaydı kalmamış olmalı; yenileri de bekler.
    public static Task<bool> LockServiceForArchiveAsync(this ApplicationDbContext db, int id) => AcquireAsync(db, $"service-{id}", "Exclusive");

    // Dönüş değeri 0 ve üstü = kilit alındı; negatif = süre doldu veya alınamadı.
    private static async Task<bool> AcquireAsync(ApplicationDbContext db, string resource, string mode)
    {
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await db.Database.ExecuteSqlRawAsync(
            "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = @mode, "
            + "@LockOwner = 'Transaction', @LockTimeout = @timeout",
            result, new SqlParameter("@resource", resource), new SqlParameter("@mode", mode),
            new SqlParameter("@timeout", TimeoutMs));
        return (int)result.Value >= 0;
    }
}
