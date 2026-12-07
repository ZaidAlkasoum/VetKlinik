using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "Tamamlandı")] Tamamlandi,
    [Display(Name = "İptal Edildi")] IptalEdildi
}

// Bir evcil hayvan için, seçilen hizmet ve hekimle alınan randevu.
public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // Başlangıç + hizmet süresi. Çakışma kontrolü bu aralık üzerinden yapılır.
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    // Süre ve ücret randevu anında hizmetten kopyalanır; hizmetin fiyatı sonra değişse de randevu bilgisi korunur.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Ret Nedeni")]
    public string? RetNedeni { get; set; }

    // Randevu tamamlandığında hekimin girdiği muayene notu.
    [StringLength(2000, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturmaTarihi { get; set; }
}
