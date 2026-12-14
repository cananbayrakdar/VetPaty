using VetPaty.Common;

namespace VetPaty.Services;

public class PetPhotoStorage : IPetPhotoStorage
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    private const string WebFolder = "/uploads/pets";

    // İzin verilen uzantılar ve dosyanın gerçek türünü gösteren ilk baytlar ("magic number").
    // Uzantı kullanıcı tarafından kolayca değiştirilir (virus.exe → kedi.jpg); ilk baytlar değiştirilemez.
    private static readonly Dictionary<string, byte[][]> Signatures = new()
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]], // "RIFF"
    };

    private readonly string _folder; // diskteki tam yol: …/wwwroot/uploads/pets

    public PetPhotoStorage(IWebHostEnvironment env)
    {
        _folder = Path.Combine(env.WebRootPath, "uploads", "pets");
    }

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
            return ServiceResult<string>.Fail(ServiceErrorType.Validation, "Fotoğraf dosyası boş.");
        if (file.Length > MaxBytes)
            return ServiceResult<string>.Fail(ServiceErrorType.Validation, "Fotoğraf en fazla 2 MB olabilir.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signatures))
            return ServiceResult<string>.Fail(ServiceErrorType.Validation, "Yalnızca JPG, PNG veya WEBP yüklenebilir.");

        // İlk baytlar uzantıyla uyuşmalı.
        var header = new byte[8];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header);
            if (!signatures.Any(sig => read >= sig.Length && header.Take(sig.Length).SequenceEqual(sig)))
                return ServiceResult<string>.Fail(ServiceErrorType.Validation, "Dosya içeriği bir resim değil veya uzantısıyla uyuşmuyor.");
        }

        // Kullanıcının verdiği dosya adı hiç kullanılmaz: GUID ad çakışmayı ve "../" gibi yol oyunlarını önler (D34).
        Directory.CreateDirectory(_folder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using (var target = File.Create(Path.Combine(_folder, fileName)))
        {
            await file.CopyToAsync(target);
        }
        return ServiceResult<string>.Success($"{WebFolder}/{fileName}");
    }

    public void Delete(string? webPath)
    {
        if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith(WebFolder + "/"))
            return;
        // Yalnızca dosya adı alınır; yol veritabanından gelse bile klasör dışına çıkılamaz.
        var fullPath = Path.Combine(_folder, Path.GetFileName(webPath));
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }
}
