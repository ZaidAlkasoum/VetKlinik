using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Kliniğin haftalık çalışma saatleri. Her gün için bir kayıt vardır (7 kayıt).
public class CalismaSaati : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açık mı?")]
    public bool Acik { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Acik && Kapanis <= Acilis)
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.", new[] { nameof(Kapanis) });
    }
}
