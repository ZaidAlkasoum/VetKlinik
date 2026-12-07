using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekimin haftanın belirli bir gününde çalıştığı saat aralığı. Örn: Pazartesi 09:00 - 13:00.
// Bir hekimin aynı gün için birden fazla aralığı olabilir (öğle arası gibi).
public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.", new[] { nameof(Bitis) });
    }
}
