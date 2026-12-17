using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetPaty.Common;
using VetPaty.Dtos.Appointments;
using VetPaty.Dtos.Vaccines;
using VetPaty.Models.Entities;
using VetPaty.Services;

namespace VetPaty.Mcp;

// Yapay zekâ asistanının çağırabildiği işlemler (F15). Description metinlerini model okur: hangi aracı ne zaman,
// hangi değerlerle çağıracağına onlara bakarak karar verir. İş kuralı burada yok, web ile aynı servisler çağrılır (S9).
// Hata McpException ile döner: mesajı asistana ulaşır, o da kullanıcıya açıklar.
[McpServerToolType]
public class VetPatyTools
{
    private readonly IAppointmentService _appointments;
    private readonly IVaccineService _vaccines;
    private readonly IPetService _pets;
    private readonly ICatalogService _catalog;
    private readonly IHttpContextAccessor _http;

    public VetPatyTools(IAppointmentService appointments, IVaccineService vaccines, IPetService pets,
        ICatalogService catalog, IHttpContextAccessor http)
    {
        _appointments = appointments;
        _vaccines = vaccines;
        _pets = pets;
        _catalog = catalog;
        _http = http;
    }

    // Kullanıcı araç parametresinden değil TOKEN'dan gelir: asistan başkasının adına işlem yapamaz (S10).
    private string CurrentUserId => _http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Bir hizmet ve gün için veterinerlerin boş randevu saatlerini listeler. Hizmet numarası bilinmiyorsa 0 gönderin: hizmet listesi döner.")]
    public async Task<List<FreeSlotsDto>> UygunSaatler(
        [Description("Hizmet numarası (ör. 1)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-21)")] DateOnly tarih)
    {
        await EnsureServiceAsync(hizmetId);

        var result = await _appointments.GetAvailabilityAsync(hizmetId, tarih);
        if (!result.Succeeded)
            throw new McpException(result.ErrorMessage!);

        return result.Value!.Select(v => new FreeSlotsDto(
            v.VeterinarianId, v.FullName,
            v.Slots.Where(s => s.IsAvailable).Select(s => s.Start.ToString("HH:mm")).ToList(), v.Reason)).ToList();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının kendi hayvanının yapılmış aşılarını ve sıradaki doz tarihlerini verir.")]
    public async Task<VaccineScheduleDto> AsiTakvimi(
        [Description("Hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Yalnızca aynı adda birden fazla hayvan varsa: seçilen hayvanın numarası")] int hayvanId = 0)
    {
        var pet = await FindPetAsync(hayvanAdi, hayvanId);
        return (await _vaccines.GetMyPetScheduleAsync(pet.Id, CurrentUserId))!;
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kullanıcının hayvanı için randevu talebi oluşturur. Talep 'Pending' (onay bekliyor) olarak kaydedilir. Önce uygun_saatler ile boş saati bulun ve kullanıcıdan onay alın.")]
    public async Task<AppointmentDto> RandevuOlustur(
        [Description("Hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("uygun_saatler sonucundaki veteriner numarası")] int veterinerId,
        [Description("Başlangıç, yerel saatle yyyy-MM-ddTHH:mm (ör. 2026-12-21T09:00)")] DateTime baslangic,
        [Description("Veterinere not, isteğe bağlı")] string not = "",
        [Description("Yalnızca aynı adda birden fazla hayvan varsa: seçilen hayvanın numarası")] int hayvanId = 0)
    {
        await EnsureServiceAsync(hizmetId);
        var pet = await FindPetAsync(hayvanAdi, hayvanId);

        var input = new AppointmentInput
        {
            PetId = pet.Id,
            ClinicServiceId = hizmetId,
            VeterinarianId = veterinerId,
            StartTime = baslangic.Kind == DateTimeKind.Utc ? baslangic.ToLocalTime() : baslangic,
            OwnerNote = not
        };

        // Web'de bu kontrolü MVC kendiliğinden yapar; burada aynı [StringLength] kurallarını biz çalıştırıyoruz.
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true))
            throw new McpException(string.Join(" ", errors.Select(e => e.ErrorMessage)));

        var result = await _appointments.CreateAsync(input, CurrentUserId);
        if (!result.Succeeded)
            throw new McpException(result.ErrorMessage!); // ör. "09:00–09:30 arası dolu."

        return AppointmentDto.From((await _appointments.GetMyAppointmentAsync(result.Value, CurrentUserId))!);
    }

    // Yalnızca kullanıcının kendi hayvanlarında arar. Aynı adda iki hayvan varsa tahmin etmez, sordurur.
    private async Task<Pet> FindPetAsync(string name, int petId)
    {
        var matches = await _pets.FindMyPetsByNameAsync(name, CurrentUserId);
        if (petId != 0)
            matches = matches.Where(p => p.Id == petId).ToList();

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new McpException($"\"{name}\" adında kayıtlı bir hayvanınız bulunamadı."),
            _ => throw new McpException(
                $"\"{name}\" adında {matches.Count} hayvanınız var. Hangisi olduğunu kullanıcıya sorun ve hayvanId ile tekrar çağırın: "
                + string.Join("; ", matches.Select(p =>
                    $"hayvanId {p.Id} = {p.Species}, {p.Breed?.Name ?? "ırkı bilinmiyor"}, doğum {p.BirthDate:dd.MM.yyyy}")))
        };
    }

    private async Task EnsureServiceAsync(int serviceId)
    {
        var services = await _catalog.GetServicesAsync(includeArchived: false);
        if (services.All(s => s.Id != serviceId))
            throw new McpException("Bu numarada bir hizmet yok. Hizmetler: "
                + string.Join("; ", services.Select(s => $"{s.Id} = {s.Name} ({s.DurationMinutes} dk, {s.Price:0.##} TL)")));
    }
}
