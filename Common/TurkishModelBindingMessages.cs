using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetPaty.Common;

// Model binding'in kendi hata mesajları (ör. sayı alanına "abc" yazılması, boş sayı alanı)
// DataAnnotations'tan gelmez ve varsayılan olarak İngilizcedir. Program.cs'te bir kez Türkçeye çevrilir.
// "{field} alanı sayı olmalıdır." mesajı istemci tarafındaki data-val-number için de kullanılır.
public static class TurkishModelBindingMessages
{
    public static void Apply(DefaultModelBindingMessageProvider m)
    {
        m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        m.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
        m.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        m.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} için geçerli değil.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçerli değil.");
        m.SetUnknownValueIsInvalidAccessor(field => $"{field} için girilen değer geçerli değil.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        m.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçerli değil.");
        m.SetValueMustBeANumberAccessor(field => $"{field} alanı sayı olmalıdır.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
    }
}
