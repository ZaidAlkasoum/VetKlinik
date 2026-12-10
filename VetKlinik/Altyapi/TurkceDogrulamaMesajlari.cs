using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetKlinik.Altyapi;

// Hata mesajı yazılmamış doğrulama kurallarına (örn. sayı alanlarına otomatik eklenen [Required]) Türkçe mesaj verir.
// Bu mesajlar hem sunucu tarafında hem de istemci tarafında (jQuery Validation) görünür.
public class TurkceDogrulamaMesajlari : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        // Sayı, saat, onay kutusu gibi boş bırakılamayan alanlara MVC'nin otomatik eklediği
        // İngilizce "required" mesajı yerine Türkçe [Required] kuralı ekle.
        var tip = context.Key.ModelType;
        if (tip.IsValueType && Nullable.GetUnderlyingType(tip) is null
            && !context.ValidationMetadata.ValidatorMetadata.OfType<RequiredAttribute>().Any())
        {
            context.ValidationMetadata.ValidatorMetadata.Add(new RequiredAttribute { ErrorMessage = "{0} alanı zorunludur." });
        }

        foreach (var kural in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (kural.ErrorMessage is not null || kural.ErrorMessageResourceName is not null)
                continue;

            kural.ErrorMessage = kural switch
            {
                RequiredAttribute => "{0} alanı zorunludur.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalıdır.",
                EmailAddressAttribute => "Geçerli bir e-posta adresi giriniz.",
                PhoneAttribute => "Geçerli bir telefon numarası giriniz.",
                CompareAttribute => "{0} ile {1} aynı olmalıdır.",
                _ => kural.ErrorMessage
            };
        }
    }

    // Model bağlama (model binding) hatalarının Türkçe karşılıkları
    public static void Uygula(MvcOptions o)
    {
        o.ModelMetadataDetailsProviders.Add(new TurkceDogrulamaMesajlari());

        var m = o.ModelBindingMessageProvider;
        m.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı giriniz.");
        m.SetValueMustNotBeNullAccessor(deger => $"'{deger}' değeri boş olamaz.");
        m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} alanı için geçerli değil.");
        m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
        m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
        m.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
        m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanı için girilen değer geçerli değil.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı giriniz.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
    }
}
