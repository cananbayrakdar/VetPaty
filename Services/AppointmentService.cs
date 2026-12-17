using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetPaty.Common;
using VetPaty.Data;
using VetPaty.Dtos.Appointments;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Services;

public class AppointmentService : IAppointmentService
{
    private const int SlotMinutes = 15;
    private const int MaxDaysAhead = 90;

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Uygun saatler ----------

    public Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilityAsync(int serviceId, DateOnly date) =>
        BuildAvailabilityAsync(serviceId, date, editing: null);

    // Düzenleme formu: randevunun kendi saati "dolu" görünmez. Sahiplik istediği için herkese açık uçtan ayrıdır.
    public async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetEditAvailabilityAsync(
        int id, int serviceId, DateOnly date, string ownerId)
    {
        var appointment = await MyAppointments(ownerId).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorType.NotFound, "Randevu bulunamadı.");
        return await BuildAvailabilityAsync(serviceId, date, appointment);
    }

    private async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> BuildAvailabilityAsync(
        int serviceId, DateOnly date, Appointment? editing)
    {
        var dateError = CheckDate(date);
        if (dateError is not null)
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorType.Validation, dateError);

        var service = await _db.ClinicServices.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null)
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorType.Validation, "Hizmet bulunamadı.");

        var hours = await GetClinicHoursAsync(date);
        var vetDays = await LoadVetDaysAsync(
            _db.Veterinarians.Where(v => v.IsActive && v.ClinicServices.Any(s => s.Id == serviceId)), date, editing?.Id);

        var duration = SnapshotFor(service, editing).Duration;
        var now = DateTime.Now;
        return ServiceResult<List<VeterinarianAvailabilityDto>>.Success(
            vetDays.Select(vet => BuildAvailability(vet, hours, date, duration, now)).ToList());
    }

    // Süre ve ücret randevu alınırken hizmetten kopyalanır (D10). Düzenlemede hizmet aynıysa üyenin aldığı
    // süre ve ücret korunur; yalnızca hizmet değişirse güncel değerler kopyalanır (D112).
    private static (int Duration, decimal Price) SnapshotFor(ClinicService service, Appointment? editing) =>
        editing is not null && editing.ClinicServiceId == service.Id
            ? (editing.DurationMinutes, editing.Price)
            : (service.DurationMinutes, service.Price);

    private static string? CheckDate(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today)
            return "Geçmiş bir tarih seçilemez.";
        if (date > today.AddDays(MaxDaysAhead))
            return $"En fazla {MaxDaysAhead} gün sonrası için randevu alınabilir.";
        return null;
    }

    // ---------- Sahiplik: kim hangi randevuya ulaşır? (D17, D18) ----------

    private IQueryable<Appointment> MyAppointments(string ownerId) =>
        _db.Appointments.Where(a => a.Pet.OwnerId == ownerId);

    // Admin tüm randevular; veteriner yalnızca kendi randevuları. Kapsam dışındaki kayıt "bulunamadı" olur.
    private IQueryable<Appointment> StaffAppointments(string currentUserId, bool isAdmin) =>
        isAdmin ? _db.Appointments : _db.Appointments.Where(a => a.Veterinarian.UserId == currentUserId);

    // ---------- Listeler ----------

    // EF bu ifadeyi SQL'e çevirir: yalnızca gereken sütunlar okunur. Üye ve personel aynı dönüşümü kullanır.
    private static readonly Expression<Func<Appointment, AppointmentListItem>> ToListItem = a => new AppointmentListItem
    {
        Id = a.Id,
        PetId = a.PetId,
        VeterinarianId = a.VeterinarianId,
        ClinicServiceId = a.ClinicServiceId,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        DurationMinutes = a.DurationMinutes,
        Price = a.Price,
        Status = a.Status,
        PetName = a.Pet.Name,
        OwnerName = a.Pet.Owner.FirstName + " " + a.Pet.Owner.LastName,
        VeterinarianName = "Dr. " + a.Veterinarian.User.FirstName + " " + a.Veterinarian.User.LastName,
        ServiceName = a.ClinicService.Name,
        OwnerNote = a.OwnerNote,
        RejectionReason = a.RejectionReason,
        CreatedAt = a.CreatedAt,
        StatusChangedAt = a.StatusChangedAt,
        ExaminationNotes = a.ExaminationNote!.Notes, // not yoksa SQL'de LEFT JOIN → null
        Treatment = a.ExaminationNote.Treatment
    };

    public Task<List<AppointmentListItem>> GetMyAppointmentsAsync(string ownerId) =>
        MyAppointments(ownerId).OrderByDescending(a => a.StartTime).Select(ToListItem).ToListAsync();

    public Task<AppointmentListItem?> GetMyAppointmentAsync(int id, string ownerId) =>
        MyAppointments(ownerId).Where(a => a.Id == id).Select(ToListItem).FirstOrDefaultAsync();

    public Task<AppointmentListItem?> GetForStaffAsync(int id, string currentUserId, bool isAdmin) =>
        StaffAppointments(currentUserId, isAdmin).Where(a => a.Id == id).Select(ToListItem).FirstOrDefaultAsync();

    public Task<List<AppointmentListItem>> GetForStaffAsync(AppointmentFilter filter, string currentUserId, bool isAdmin)
    {
        var query = StaffAppointments(currentUserId, isAdmin);

        if (filter.Status == AppointmentFilter.Valid)
            query = query.Where(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected);
        else if (Enum.TryParse<AppointmentStatus>(filter.Status, out var status))
            query = query.Where(a => a.Status == status);

        if (filter.VeterinarianId is not null)
            query = query.Where(a => a.VeterinarianId == filter.VeterinarianId);

        if (filter.From is DateOnly from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }
        if (filter.To is DateOnly to)
        {
            var end = to.ToDateTime(TimeOnly.MaxValue); // bitiş günü dahil
            query = query.Where(a => a.StartTime <= end);
        }

        return query.OrderByDescending(a => a.StartTime).Select(ToListItem).ToListAsync();
    }

    public async Task<VetPanelDto> GetVetPanelAsync(string currentUserId)
    {
        var now = DateTime.Now;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var items = await StaffAppointments(currentUserId, isAdmin: false)
            .Where(a => a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved
                        || (a.Status == AppointmentStatus.Completed && a.StartTime >= today && a.StartTime < tomorrow))
            .OrderBy(a => a.StartTime)
            .Select(ToListItem)
            .ToListAsync();

        var approved = items.Where(i => i.Status == AppointmentStatus.Approved).ToList();
        return new VetPanelDto(
            Pending: items.Where(i => i.Status == AppointmentStatus.Pending).ToList(),
            ToComplete: approved.Where(i => i.StartTime <= now).ToList(), // başladı ama kapatılmadı (önceki günler dahil)
            Today: items.Where(i => i.Status == AppointmentStatus.Completed)
                .Concat(approved.Where(i => i.StartTime > now && i.StartTime < tomorrow)).ToList(),
            Upcoming: approved.Where(i => i.StartTime >= tomorrow).ToList());
    }

    // ---------- Durum değişiklikleri ----------

    public Task<ServiceResult> CancelAsync(int id, string ownerId) =>
        ExecuteAsync(MyAppointments(ownerId), id, AppointmentAction.CancelByMember,
            a => SetStatus(a, AppointmentStatus.Cancelled));

    public Task<ServiceResult> ApproveAsync(int id, DateTime seenStart, string currentUserId, bool isAdmin) =>
        ExecuteAsync(StaffAppointments(currentUserId, isAdmin), id, AppointmentAction.Approve,
            a => SetStatus(a, AppointmentStatus.Approved), seenStart);

    public Task<ServiceResult> RejectAsync(int id, DateTime seenStart, AppointmentReasonInput input, string currentUserId, bool isAdmin) =>
        ExecuteAsync(StaffAppointments(currentUserId, isAdmin), id, AppointmentAction.Reject,
            a => SetStatus(a, AppointmentStatus.Rejected, input.Reason), seenStart);

    public Task<ServiceResult> CancelByAdminAsync(int id, AppointmentReasonInput input) =>
        ExecuteAsync(_db.Appointments, id, AppointmentAction.CancelByAdmin,
            a => SetStatus(a, AppointmentStatus.Cancelled, input.Reason));

    public Task<ServiceResult> CompleteAsync(int id, DateTime seenStart, string currentUserId, bool isAdmin) =>
        ExecuteAsync(StaffAppointments(currentUserId, isAdmin), id, AppointmentAction.Complete,
            a => SetStatus(a, AppointmentStatus.Completed), seenStart);

    // Randevu başına bir not: yoksa oluşturulur, varsa güncellenir.
    public Task<ServiceResult> SaveNoteAsync(int id, ExaminationNoteInput input, string currentUserId, bool isAdmin) =>
        ExecuteAsync(StaffAppointments(currentUserId, isAdmin), id, AppointmentAction.WriteNote, a =>
        {
            a.ExaminationNote ??= new ExaminationNote { CreatedAt = DateTime.Now };
            a.ExaminationNote.Notes = input.Notes.Trim();
            a.ExaminationNote.Treatment = Clean(input.Treatment);
        });

    public Task<ServiceResult> DeleteAsync(int id) =>
        ExecuteAsync(_db.Appointments, id, AppointmentAction.Delete, a => _db.Appointments.Remove(a));

    // Var olan randevuya dokunan her işlemin ortak yolu: kilit → sahiplik → durum kuralı → değişiklik → kayıt.
    // Kilit sayesinde "veteriner onaylıyor" ile "üye iptal ediyor" aynı anda gelirse ikincisi güncel durumu görür.
    private async Task<ServiceResult> ExecuteAsync(
        IQueryable<Appointment> scope, int id, AppointmentAction action, Action<Appointment> change,
        DateTime? seenStart = null)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.LockAppointmentAsync(id))
            return ServiceResult.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        var appointment = await scope.Include(a => a.ExaminationNote).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult.Fail(ServiceErrorType.NotFound, "Randevu bulunamadı.");

        // Personel sayfayı açtıktan sonra üye saati değiştirmiş olabilir: görmediği saati onaylamasın (D125).
        if (seenStart is not null && appointment.StartTime != seenStart)
            return ServiceResult.Fail(ServiceErrorType.Conflict,
                "Randevu değişti, sayfayı yenileyin. Güncel bilgileri kontrol edip tekrar deneyin.");

        var problem = AppointmentRules.Check(action, appointment.Status, appointment.StartTime, DateTime.Now);
        if (problem is not null)
            return ServiceResult.Fail(ServiceErrorType.Conflict, problem);

        change(appointment);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    private static void SetStatus(Appointment appointment, AppointmentStatus status, string? reason = null)
    {
        appointment.Status = status;
        appointment.RejectionReason = Clean(reason);
        appointment.StatusChangedAt = DateTime.Now;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // ---------- Oluşturma ve düzenleme ----------

    public Task<ServiceResult<int>> CreateAsync(AppointmentInput input, string ownerId) =>
        SaveAsync(input, ownerId, appointmentId: null);

    public Task<ServiceResult<int>> UpdateAsync(int id, AppointmentInput input, string ownerId) =>
        SaveAsync(input, ownerId, id);

    // ARCHITECTURE §5'teki 10 kural burada, kilit altında kontrol edilir; oluşturma ve düzenleme aynı yoldan geçer (D14).
    // Formdaki saat listesi yalnızca bilgi verir; arada başkası aynı saati almış olabilir.
    private async Task<ServiceResult<int>> SaveAsync(AppointmentInput input, string ownerId, int? appointmentId)
    {
        var petId = input.PetId!.Value;
        var vetId = input.VeterinarianId!.Value;
        var serviceId = input.ClinicServiceId!.Value;
        var start = input.StartTime!.Value;
        var date = DateOnly.FromDateTime(start);

        // Veritabanı gerektirmeyen kontroller kilitten önce: hatalı istek kimseyi bekletmez.
        var dateError = CheckDate(date);
        if (dateError is not null)
            return Invalid(dateError);
        if (start.TimeOfDay.Ticks % TimeSpan.FromMinutes(SlotMinutes).Ticks != 0)
            return Invalid($"Randevu saati {SlotMinutes} dakikalık adımlarla seçilmeli.");

        // Hata dönüşlerinde commit edilmeyen transaction, using sonunda geri alınır ve kilitler bırakılır.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Sabit sıra (AppointmentLocks): randevu → hayvan → veteriner → hizmet. Düzenlemede YENİ hayvan ve YENİ
        // veteriner kilitlenir; eskilerin kilidi gerekmez, çünkü eski saat yalnızca boşalır ve çakışma yaratamaz (D42).
        if ((appointmentId is int lockId && !await _db.LockAppointmentAsync(lockId))
            || !await _db.LockPetAsync(petId)
            || !await _db.LockVetAsync(vetId)
            || !await _db.LockServiceForBookingAsync(serviceId))
            return ServiceResult<int>.Fail(ServiceErrorType.Conflict, AppointmentLocks.BusyMessage);

        // Düzenleme: randevu üyenin mi ve hâlâ düzenlenebilir mi?
        Appointment? existing = null;
        if (appointmentId is not null)
        {
            existing = await MyAppointments(ownerId).FirstOrDefaultAsync(a => a.Id == appointmentId);
            if (existing is null)
                return ServiceResult<int>.Fail(ServiceErrorType.NotFound, "Randevu bulunamadı.");

            var editProblem = AppointmentRules.Check(AppointmentAction.Edit, existing.Status, existing.StartTime, DateTime.Now);
            if (editProblem is not null)
                return ServiceResult<int>.Fail(ServiceErrorType.Conflict, editProblem);
        }

        // 1. Hayvan giriş yapan üyenin mi? Değilse "yok" sayılır → 404 (D17).
        var pet = await _db.Pets.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive);
        if (pet is null)
            return ServiceResult<int>.Fail(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        // 2. Hizmet aktif mi?
        var service = await _db.ClinicServices.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null)
            return Invalid("Hizmet bulunamadı.");

        // 3. Veteriner aktif mi ve bu hizmeti veriyor mu?
        var vet = (await LoadVetDaysAsync(_db.Veterinarians.Where(v =>
            v.Id == vetId && v.IsActive && v.ClinicServices.Any(s => s.Id == serviceId)), date, appointmentId)).SingleOrDefault();
        if (vet is null)
            return Invalid("Seçilen veteriner bu hizmeti vermiyor.");

        // 4–8. Geçmiş zaman, klinik saati, mesai, izin, veterinerin dolu saatleri: listeyle aynı metot.
        var (duration, price) = SnapshotFor(service, existing);
        var end = start.AddMinutes(duration);
        var problem = FindProblem(start, end, await GetClinicHoursAsync(date), vet, DateTime.Now);
        if (problem is not null)
            return ServiceResult<int>.Fail(ServiceErrorType.Conflict, $"{vet.FullName}, {start:dd.MM.yyyy HH:mm}: {problem}");

        // 10. Hayvanın aynı saatte başka bir randevusu var mı? (düzenlenen randevunun kendisi hariç)
        var petBusy = await _db.Appointments.Active()
            .Where(a => a.PetId == petId && a.Id != appointmentId && a.StartTime < end && start < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();
        if (petBusy is not null)
            return ServiceResult<int>.Fail(ServiceErrorType.Conflict,
                $"{pet.Name} için {petBusy.StartTime:HH:mm}–{petBusy.EndTime:HH:mm} arasında başka bir randevu var.");

        // 9. Kayıt. Yeni randevu Pending başlar; düzenlenen zaten Pending'dir.
        var appointment = existing ?? new Appointment { Status = AppointmentStatus.Pending, CreatedAt = DateTime.Now };
        appointment.PetId = petId;
        appointment.VeterinarianId = vetId;
        appointment.ClinicServiceId = serviceId;
        appointment.StartTime = start;
        appointment.EndTime = end;
        appointment.DurationMinutes = duration;
        appointment.Price = price;
        appointment.OwnerNote = Clean(input.OwnerNote);
        if (existing is null)
            _db.Appointments.Add(appointment);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync(); // bütün kilitler burada kendiliğinden bırakılır
        return ServiceResult<int>.Success(appointment.Id);
    }

    private static ServiceResult<int> Invalid(string message) =>
        ServiceResult<int>.Fail(ServiceErrorType.Validation, message);

    // ---------- Saat üretimi (D23) ----------

    private static VeterinarianAvailabilityDto BuildAvailability(
        VetDay vet, ClinicWorkingHours hours, DateOnly date, int durationMinutes, DateTime now)
    {
        var slots = new List<SlotDto>();
        if (!hours.IsClosed)
        {
            // Her mesai aralığında 15 dakikalık adımlarla başlangıç saati üretilir: 09:00, 09:15, 09:30...
            foreach (var shift in vet.Shifts)
            {
                var shiftEnd = date.ToDateTime(shift.EndTime);
                for (var start = date.ToDateTime(shift.StartTime); start < shiftEnd; start = start.AddMinutes(SlotMinutes))
                {
                    var end = start.AddMinutes(durationMinutes);
                    var problem = FindProblem(start, end, hours, vet, now);
                    slots.Add(new SlotDto(start, end, problem is null, problem));
                }
            }
        }

        string? reason = null;
        if (hours.IsClosed)
            reason = $"Klinik {date.DayOfWeek.ToTurkish()} günü kapalı.";
        else if (slots.Count == 0)
            reason = $"{date.DayOfWeek.ToTurkish()} günü çalışmıyor.";
        else if (!slots.Any(s => s.IsAvailable))
            reason = "Bu gün için uygun saat yok.";

        return new VeterinarianAvailabilityDto(vet.Id, vet.FullName, reason, slots);
    }

    // Bir saatin uygunluğuna karar veren TEK yer (ARCHITECTURE §5, kural 4–8).
    // Uygunsa null, değilse kullanıcıya gösterilecek neden döner.
    private static string? FindProblem(DateTime start, DateTime end, ClinicWorkingHours hours, VetDay vet, DateTime now)
    {
        // 4. Geçmiş bir zaman değil mi?
        if (start <= now)
            return "Bu saat geçti.";

        // 5. Başlangıç ve bitiş klinik saatlerine sığıyor mu?
        var date = DateOnly.FromDateTime(start);
        if (hours.IsClosed)
            return $"Klinik {date.DayOfWeek.ToTurkish()} günü kapalı.";
        if (start < date.ToDateTime(hours.Open!.Value) || end > date.ToDateTime(hours.Close!.Value))
            return $"Klinik saatleri dışında ({hours.Open:HH:mm}–{hours.Close:HH:mm}).";

        // 6. Başlangıç ve bitiş AYNI mesai aralığına sığıyor mu? Öğle arasını aşan randevu verilmez.
        var shift = vet.Shifts.FirstOrDefault(s =>
            start >= date.ToDateTime(s.StartTime) && start < date.ToDateTime(s.EndTime));
        if (shift is null)
            return "Veterinerin mesai saatleri dışında.";
        if (end > date.ToDateTime(shift.EndTime))
            return $"Hizmet {(end - start).TotalMinutes:0} dk sürüyor, mesai bitişine ({shift.EndTime:HH:mm}) sığmıyor.";

        // 7. Veteriner izinli değil mi? İznin sebebi bilerek yazılmaz.
        if (vet.TimeOffs.Any(t => t.Start < end && start < t.End))
            return "Veteriner izinli.";

        // 8. Çakışma: mevcut.Başlangıç < yeni.Bitiş VE yeni.Başlangıç < mevcut.Bitiş. Uç uca randevu çakışma değildir.
        var busy = vet.Busy.FirstOrDefault(b => b.Start < end && start < b.End);
        if (busy is not null)
            return $"{busy.Start:HH:mm}–{busy.End:HH:mm} arası dolu.";

        return null;
    }

    // ---------- Veri okuma ----------

    private Task<ClinicWorkingHours> GetClinicHoursAsync(DateOnly date) =>
        _db.ClinicWorkingHours.AsNoTracking().FirstAsync(h => h.DayOfWeek == date.DayOfWeek);

    // Verilen veterinerlerin o günkü mesaisi, izinleri ve aktif randevuları (düzenlenen randevu hariç).
    private async Task<List<VetDay>> LoadVetDaysAsync(
        IQueryable<Veterinarian> vets, DateOnly date, int? exceptAppointmentId)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var dayOfWeek = date.DayOfWeek;

        var rows = await vets
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .Select(v => new
            {
                v.Id, v.User.FirstName, v.User.LastName,
                Shifts = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .Select(a => new Shift(a.StartTime, a.EndTime)).ToList(),
                TimeOffs = v.TimeOffs
                    .Where(t => t.StartDateTime < dayEnd && dayStart < t.EndDateTime)
                    .Select(t => new Period(t.StartDateTime, t.EndDateTime)).ToList()
            })
            .ToListAsync();

        // Tüm veterinerlerin randevuları tek sorguda gelir; veteriner başına ayrı sorgu atılmaz.
        var vetIds = rows.Select(r => r.Id).ToList();
        var appointments = await _db.Appointments.Active()
            .Where(a => vetIds.Contains(a.VeterinarianId) && a.Id != exceptAppointmentId
                        && a.StartTime < dayEnd && dayStart < a.EndTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        return rows.Select(r => new VetDay(
            r.Id, $"Dr. {r.FirstName} {r.LastName}", r.Shifts, r.TimeOffs,
            appointments.Where(a => a.VeterinarianId == r.Id).Select(a => new Period(a.StartTime, a.EndTime)).ToList()
        )).ToList();
    }

    // Yalnızca bu servisin içinde kullanılan küçük taşıyıcılar.
    private record Shift(TimeOnly StartTime, TimeOnly EndTime);
    private record Period(DateTime Start, DateTime End);
    private record VetDay(int Id, string FullName, List<Shift> Shifts, List<Period> TimeOffs, List<Period> Busy);
}
