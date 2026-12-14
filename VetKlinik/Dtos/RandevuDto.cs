using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// Randevu bilgisi. Hayvan, hizmet ve hekim adları da eklenir; böylece istemcinin ayrıca sorgu yapmasına gerek kalmaz.
public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    int HizmetId,
    string HizmetAdi,
    int VeterinerId,
    string VeterinerAdi,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum,     // enum adı (filtrede kullanılan değer): "Bekliyor", "Onaylandi", "IptalEdildi" ...
    string DurumAdi,  // ekranda gösterilecek Türkçe ad: "Bekliyor", "Onaylandı", "İptal Edildi" ...
    string? SahipNotu,
    string? RetNedeni,
    string? MuayeneNotu);

// POST api/randevular isteğinin gövdesi.
// [ApiController] bu kuralları otomatik kontrol eder; kurala uymayan istek action'a gelmeden 400 ile döner.
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    // Boş bırakılabilen (?) tip + [Required]: alan hiç gönderilmezse null kalır ve "zorunlu" hatası verilir.
    [Required(ErrorMessage = "Randevu başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    public string? SahipNotu { get; set; }
}
