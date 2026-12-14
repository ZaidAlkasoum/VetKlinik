using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Dtos;

// Evcil hayvan bilgisi. Sahibin sadece adı verilir (e-posta, telefon gibi kişisel bilgiler verilmez).
public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo, string SahipAdi);

// Tek bir aşı kaydı. DateOnly alanlar JSON'da "2026-12-12" biçiminde yazılır.
public record AsiKaydiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? VeterinerAdi, string? Notlar)
{
    // Entity -> DTO dönüşümü. REST API ve MCP aracı (asi_takvimi) aynı dönüşümü kullanır.
    public static AsiKaydiDto Olustur(AsiKaydi kayit) =>
        new(kayit.Id, kayit.AsiAdi, kayit.YapilmaTarihi, kayit.SonrakiDozTarihi, kayit.Veteriner?.AdSoyad, kayit.Notlar);
}

// Bir hayvanın aşı geçmişi, yaklaşan ve geciken aşıları (hesaplama AsiService içinde yapılır).
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiKaydiDto> Gecmis, List<AsiKaydiDto> Yaklasan, List<AsiKaydiDto> Geciken)
{
    public static AsiTakvimiDto Olustur(AsiTakvimi takvim) =>
        new(takvim.Hayvan.Id,
            takvim.Hayvan.Ad,
            takvim.Gecmis.Select(AsiKaydiDto.Olustur).ToList(),
            takvim.Yaklasan.Select(AsiKaydiDto.Olustur).ToList(),
            takvim.Geciken.Select(AsiKaydiDto.Olustur).ToList());
}
