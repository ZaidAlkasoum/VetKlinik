using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Yönetim paneli "Özet" sayfasındaki sayılar ve tablolar.
public class AdminPanelViewModel
{
    public DateOnly Bugun { get; set; }
    public int BugunkuRandevuSayisi { get; set; }
    public int OnayBekleyenSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public decimal BuAyCiro { get; set; }
    public List<Randevu> OnayBekleyenRandevular { get; set; } = new();
    public List<Randevu> BugununRandevulari { get; set; } = new();
}

// Hekim ekleme ve düzenleme formu.
// Hekim bilgileri Veterinerler tablosuna, e-posta ve şifre hekimin kullanıcı hesabına (AspNetUsers) yazılır.
public class VeterinerFormViewModel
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

    // Hekim bu adresle giriş yapar. Hekim eklendikten sonra değiştirilemez.
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    // Yeni hekimde zorunludur (controller'da kontrol edilir). Düzenlemede boş bırakılırsa şifre değişmez.
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // Formda işaretlenen onay kutularının Id'leri
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Onay kutularını göstermek için tüm seçenekler (formdan gelmez, controller doldurur)
    public List<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
}

// Hekim detay sayfasındaki "yeni müsaitlik" formu.
public class AdminMusaitlikViewModel
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}

// Hekim detay sayfası: hekim bilgileri, haftalık müsaitlik, yaklaşan randevular ve müsaitlik ekleme formu.
public class AdminVeterinerDetayViewModel
{
    public Veteriner Veteriner { get; set; } = new();
    public List<Musaitlik> Musaitlikler { get; set; } = new();
    public List<Randevu> YaklasanRandevular { get; set; } = new();
    public AdminMusaitlikViewModel YeniMusaitlik { get; set; } = new();
}

// Kullanıcılar listesinin bir satırı.
public class AdminKullaniciSatiri
{
    public string AdSoyad { get; set; } = string.Empty;
    public string? Eposta { get; set; }
    public string? Telefon { get; set; }
    public IList<string> Roller { get; set; } = new List<string>();
    public int EvcilHayvanSayisi { get; set; }
}

// Kullanıcılar sayfası: arama kutusundaki metin ve bulunan kullanıcılar.
public class AdminKullanicilarViewModel
{
    public string? Arama { get; set; }
    public List<AdminKullaniciSatiri> Kullanicilar { get; set; } = new();
}
