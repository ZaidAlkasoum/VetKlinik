using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

// Bir üyeye (hayvan sahibine) ait evcil hayvan.
public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500.0, ErrorMessage = "Kilo {1} ile {2} kg arasında olmalıdır.")]
    [Precision(5, 2)]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // wwwroot altındaki fotoğraf dosyasının yolu (isteğe bağlı).
    [StringLength(200)]
    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    // Hayvanın sahibi olan üye.
    [Required(ErrorMessage = "Hayvanın sahibini seçin.")]
    [Display(Name = "Sahibi")]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Doğum tarihi bugünden sonra olamaz.", new[] { nameof(DogumTarihi) });
    }
}
