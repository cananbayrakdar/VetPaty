namespace VetPaty.Common;

// Doğum tarihinden okunur yaş metni: "2 yaş 3 ay", "5 aylık", "12 günlük". Yaş saklanmaz, her gösterimde hesaplanır.
public static class AgeText
{
    public static string From(DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month;
        if (today.Day < birthDate.Day)
            months--; // ay günü henüz dolmadı

        if (months < 1)
            return $"{today.DayNumber - birthDate.DayNumber} günlük";
        if (months < 12)
            return $"{months} aylık";
        return months % 12 == 0 ? $"{months / 12} yaş" : $"{months / 12} yaş {months % 12} ay";
    }
}
