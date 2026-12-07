using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte görev yapan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [StringLength(20, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [StringLength(1000, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    // Hekimin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolündedir).
    public string KullaniciId { get; set; } = string.Empty;
    public Kullanici? Kullanici { get; set; }

    // Çoka-çok ilişkiler: bir hekimin birden fazla uzmanlığı ve verebildiği birden fazla hizmet olabilir.
    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Haftalık müsaitlik saatleri. Randevular sadece bu aralıklara alınabilir.
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
