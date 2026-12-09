using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon (isteğe bağlı)")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler aynı değil.")]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}

public class ProfilViewModel
{
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public IList<string> Roller { get; set; } = new List<string>();
    public bool McpAnahtariVar { get; set; }
    public DateTime? McpAnahtarTarihi { get; set; }
    public string McpAdresi { get; set; } = string.Empty;
}

public class AnaSayfaViewModel
{
    public List<CalismaSaati> CalismaSaatleri { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
    public DateTime Simdi { get; set; }
}
