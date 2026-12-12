using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.ViewModels;

// Evcil hayvan ekleme/düzenleme formu. Fotoğraf dosyası (IFormFile) entity'de olmadığı için ayrı bir model kullanılır.
// Doğrulama kuralları EvcilHayvan entity'si ile aynıdır.
public class UyeEvcilHayvanFormViewModel : IValidatableObject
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

    // [Required] sadece Türkçe "zorunlu" mesajı için (yazılmazsa istemci tarafında İngilizce mesaj çıkıyor)
    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500.0, ErrorMessage = "Kilo {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Düzenleme sayfasında mevcut fotoğrafı göstermek için. Formdan gelmez, veritabanından doldurulur.
    [BindNever]
    public string? MevcutFotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Doğum tarihi bugünden sonra olamaz.", new[] { nameof(DogumTarihi) });
    }
}

// "Hayvanlarım" sayfasındaki bir hayvan kartı
public class UyeHayvanKartiViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;
    public string Yas { get; set; } = string.Empty;
    public AsiKaydi? SiradakiAsi { get; set; }
    public int GecikenAsiSayisi { get; set; }
    public Randevu? SiradakiRandevu { get; set; }
}

// Hayvanın detay sayfası (aşı karnesi)
public class UyeHayvanDetayViewModel
{
    // Takvim.Hayvan: hayvanın kendisi; Gecmis/Yaklasan/Geciken: aşı kayıtları
    public AsiTakvimi Takvim { get; set; } = null!;
    public List<Randevu> Randevular { get; set; } = new();
    public string Yas { get; set; } = string.Empty;
    public DateOnly Bugun { get; set; }
}

// Üyenin randevu listesi
public class UyeRandevuListesiViewModel
{
    public List<Randevu> Yaklasan { get; set; } = new();
    public List<Randevu> Gecmis { get; set; } = new();
    public DateTime Simdi { get; set; }
}

// Randevu alma formu. Hekim ve saat, sayfadaki boş saat düğmelerinden biri seçilince gizli alanlara yazılır.
public class UyeRandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [Display(Name = "Tarih")]
    public DateOnly Tarih { get; set; }

    [Required(ErrorMessage = "Lütfen boş saatlerden birini seçin.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Lütfen boş saatlerden birini seçin.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Hekime notunuz (isteğe bağlı)")]
    public string? SahipNotu { get; set; }
}

public static class UyeYardimcilari
{
    // Doğum tarihine göre yaş: "2 yaşında", bir yaşından küçükse "7 aylık"
    public static string YasMetni(DateOnly dogumTarihi, DateOnly bugun)
    {
        int ay = (bugun.Year - dogumTarihi.Year) * 12 + bugun.Month - dogumTarihi.Month;
        if (bugun.Day < dogumTarihi.Day)
            ay--; // ayın günü henüz gelmediyse o ay tamamlanmamıştır

        if (ay >= 12)
            return $"{ay / 12} yaşında";
        if (ay >= 1)
            return $"{ay} aylık";
        return "1 aylıktan küçük";
    }

    // Üye, bekleyen veya onaylanmış randevusunu saati gelmeden iptal edebilir (kural RandevuService.IptalEtAsync'te).
    // Bu metot sadece "İptal et" düğmesinin gösterilip gösterilmeyeceğine karar verir.
    public static bool IptalEdilebilir(Randevu randevu, DateTime simdi) =>
        (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi) && randevu.Baslangic > simdi;
}
