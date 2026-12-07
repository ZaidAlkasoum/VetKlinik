using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

// Kliniğin sunduğu hizmetler: muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Randevu çakışma hesabında bu süre kullanılır.
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; } = 30;

    [Range(0.0, 100000.0, ErrorMessage = "Ücret {1} ile {2} arasında olmalıdır.")]
    [Precision(10, 2)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Pasif hizmetler için yeni randevu alınamaz ama eski randevular bozulmaz.
    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
