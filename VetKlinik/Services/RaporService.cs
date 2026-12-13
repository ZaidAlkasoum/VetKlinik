using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class HizmetRaporSatiri
{
    public int HizmetId { get; init; }
    public string HizmetAdi { get; init; } = string.Empty;
    public int RandevuSayisi { get; init; }
    public int TamamlananSayisi { get; init; }
    public decimal Ciro { get; init; }
}

// Raporlama sorguları (LINQ GroupBy ile veritabanında hesaplanır).
public class RaporService
{
    private readonly AppDbContext _db;

    public RaporService(AppDbContext db)
    {
        _db = db;
    }

    // Hizmet türüne göre randevu sayısı ve ciro. Ciro sadece tamamlanan randevulardan hesaplanır.
    public async Task<List<HizmetRaporSatiri>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular.AktifOlanlar();

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis.HasValue)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        return await sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new HizmetRaporSatiri
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.Ad,
                RandevuSayisi = g.Count(),
                TamamlananSayisi = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? 1 : 0),
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)
            })
            .OrderByDescending(s => s.Ciro)
            .ThenByDescending(s => s.RandevuSayisi)
            .ToListAsync();
    }
}
