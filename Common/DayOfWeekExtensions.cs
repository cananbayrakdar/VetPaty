using System.Globalization;

namespace VetPaty.Common;

public static class DayOfWeekExtensions
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // DayOfWeek.Monday → "Pazartesi". Gün adlarını elle yazmak yerine .NET'in tr-TR kültüründen alıyoruz.
    public static string ToTurkish(this DayOfWeek day) => Turkish.DateTimeFormat.GetDayName(day);

    // .NET'te hafta Pazar = 0 ile başlar; Türkiye'de Pazartesi ile. Sıralama için: Pazartesi = 0 … Pazar = 6.
    public static int MondayFirstIndex(this DayOfWeek day) => ((int)day + 6) % 7;
}
