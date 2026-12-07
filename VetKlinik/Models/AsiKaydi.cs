using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Bir evcil hayvana yapılan aşı ve bir sonraki doz tarihi.
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapilmaTarihi { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    // Aşıyı yapan hekim (klinik dışında yapılan aşılar için boş olabilir).
    [Display(Name = "Uygulayan Hekim")]
    public int? VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Aşının yapıldığı tarih bugünden sonra olamaz.", new[] { nameof(YapilmaTarihi) });

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapilmaTarihi)
            yield return new ValidationResult("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", new[] { nameof(SonrakiDozTarihi) });
    }
}
