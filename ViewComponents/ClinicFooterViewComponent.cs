using Microsoft.AspNetCore.Mvc;
using VetPaty.Services;

namespace VetPaty.ViewComponents;

// ViewComponent: kendi verisini kendisi getiren küçük bir view parçası. Layout'un controller'ı olmadığı için
// footer'daki klinik iletişim bilgilerini her sayfada göstermenin yolu bu.
// Layout'ta: @await Component.InvokeAsync("ClinicFooter") → Views/Shared/Components/ClinicFooter/Default.cshtml
public class ClinicFooterViewComponent : ViewComponent
{
    private readonly IClinicSettingsService _settings;

    public ClinicFooterViewComponent(IClinicSettingsService settings)
    {
        _settings = settings;
    }

    public async Task<IViewComponentResult> InvokeAsync() => View(await _settings.GetAsync());
}
