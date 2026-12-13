using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.ViewModels;

// Hekimin "Bugün" sayfası
public class HekimPanelViewModel
{
    // Hekim.Musaitlikler: haftalık müsaitlik saatleri
    public Veteriner Hekim { get; set; } = null!;
    public DateOnly Bugun { get; set; }
    public List<Randevu> BugunkuRandevular { get; set; } = new();
    public List<Randevu> OnayBekleyenler { get; set; } = new();
    public int BuHaftaTamamlanan { get; set; }
}

// Hekimin randevu listesi (durum filtresiyle)
public class HekimRandevuListesiViewModel
{
    [Display(Name = "Durum")]
    public RandevuDurumu? Durum { get; set; }

    public List<Randevu> Randevular { get; set; } = new();
}

// Hekimin randevu detay sayfası
public class HekimRandevuDetayViewModel
{
    public Randevu Randevu { get; set; } = null!;
    public AsiTakvimi Takvim { get; set; } = null!;
    public string HayvanYasi { get; set; } = string.Empty;

    // Onaylanmış randevunun günü geldiyse veya randevu tamamlandıysa muayene notu girilebilir
    public bool MuayeneNotuGirilebilir { get; set; }

    // Sayfadaki ret ve muayene notu formlarının alanları (istemci tarafı doğrulama bu kurallardan oluşur)
    [StringLength(500, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Ret nedeni (isteğe bağlı)")]
    public string? RetNedeni { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }
}
