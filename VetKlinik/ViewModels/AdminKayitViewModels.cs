using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.ViewModels;

// ---------- Randevular ----------

// Admin randevu listesi: filtre değerleri ve filtreye uyan randevular.
public class AdminRandevuListeViewModel
{
    [Display(Name = "Durum")]
    public RandevuDurumu? Durum { get; set; }

    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    public List<Randevu> Randevular { get; set; } = new();
    public List<SelectListItem> Veterinerler { get; set; } = new();

    // Saati geçtiği hâlde hâlâ "Bekliyor" duran randevuları listede işaretlemek için kullanılır.
    public DateTime Simdi { get; set; }
}

// Admin randevu ekleme/düzenleme formu. Durum, muayene notu ve ret nedeni sadece düzenlemede kullanılır.
public class AdminRandevuFormViewModel
{
    public int Id { get; set; }

    // Seçim kutularında "seçin" satırı boş değer gönderir; alanlar bu yüzden int? ve [Required].
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
    [Display(Name = "Tarih ve saat")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Sahibin notu")]
    public string? SahipNotu { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Ret nedeni")]
    public string? RetNedeni { get; set; }

    [StringLength(2000, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }

    public List<SelectListItem> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();
    public List<SelectListItem> Veterinerler { get; set; } = new();

    // Formdaki seçimlerden servis katmanının beklediği talebi oluşturur.
    // Sadece ModelState geçerliyken çağrılır; o durumda [Required] alanlar doludur (! bu yüzden güvenli).
    public RandevuTalebi TalebeCevir() =>
        new RandevuTalebi(EvcilHayvanId!.Value, HizmetId!.Value, VeterinerId!.Value, Baslangic!.Value, SahipNotu);
}

// ---------- Evcil hayvanlar ----------

// Admin evcil hayvan listesi: arama metni ve sonuçlar.
public class AdminEvcilHayvanListeViewModel
{
    [Display(Name = "Hayvan veya sahip ara")]
    public string? Arama { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
}

// Admin evcil hayvan detayı: hayvan + sahibi, aşı takvimi (AsiService'ten) ve randevuları.
public class AdminEvcilHayvanDetayViewModel
{
    public EvcilHayvan Hayvan { get; set; } = new();
    public List<AsiKaydi> AsiGecmisi { get; set; } = new();
    public List<AsiKaydi> YaklasanDozlar { get; set; } = new();
    public List<AsiKaydi> GecikenDozlar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}

// Doğum tarihinden okunabilir yaş metni üretir: "3 yaş", "7 ay" veya "1 aydan küçük".
public static class AdminYasHesabi
{
    public static string Yas(DateOnly dogumTarihi)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        int ay = (bugun.Year - dogumTarihi.Year) * 12 + (bugun.Month - dogumTarihi.Month);
        if (bugun.Day < dogumTarihi.Day)
            ay--; // bu ayki doğum günü henüz gelmedi

        if (ay < 1)
            return "1 aydan küçük";
        if (ay < 12)
            return $"{ay} ay";
        return $"{ay / 12} yaş";
    }
}

// ---------- Aşı kayıtları ----------

// Admin aşı kaydı listesi: hayvan filtresi ve kayıtlar.
public class AdminAsiKaydiListeViewModel
{
    [Display(Name = "Evcil hayvan")]
    public int? EvcilHayvanId { get; set; }

    public List<AsiKaydi> Kayitlar { get; set; } = new();
    public HashSet<int> SonDozIdleri { get; set; } = new();
    public List<SelectListItem> Hayvanlar { get; set; } = new();
}

// ---------- Raporlar ----------

// Hizmet raporu: tarih aralığı, rapor satırları ve tablonun altındaki toplamlar.
public class AdminRaporViewModel
{
    [Display(Name = "Başlangıç tarihi")]
    public DateOnly? Baslangic { get; set; }

    [Display(Name = "Bitiş tarihi")]
    public DateOnly? Bitis { get; set; }

    public List<HizmetRaporSatiri> Satirlar { get; set; } = new();

    // Toplamlar LINQ Sum ile satırlardan hesaplanır.
    public int ToplamRandevu => Satirlar.Sum(s => s.RandevuSayisi);
    public int ToplamTamamlanan => Satirlar.Sum(s => s.TamamlananSayisi);
    public decimal ToplamCiro => Satirlar.Sum(s => s.Ciro);
}
