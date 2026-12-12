using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Bir hayvanın aşı geçmişi + yaklaşan ve geciken dozları.
public record AsiTakvimi(EvcilHayvan Hayvan, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan, List<AsiKaydi> Geciken);

// Aşı takvimi iş kuralları (MVC sayfası, REST API ve MCP aracı bu sınıfı kullanır).
public class AsiService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public AsiService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    public async Task<AsiTakvimi?> TakvimGetirAsync(int evcilHayvanId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari).ThenInclude(a => a.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan is null)
            return null;

        var bugun = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime);

        // Geçmiş: tüm kayıtlar, en yeniden eskiye
        var gecmis = hayvan.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).ToList();

        // Her aşının sadece en son yapılan dozu önemlidir (eski dozun "sonraki doz" tarihi artık geçerli değildir).
        var sonDozlar = gecmis
            .GroupBy(a => a.AsiAdi.Trim().ToLower())
            .Select(grup => grup.OrderByDescending(a => a.YapilmaTarihi).First())
            .Where(a => a.SonrakiDozTarihi != null)
            .ToList();

        var yaklasan = sonDozlar.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).ToList();
        var geciken = sonDozlar.Where(a => a.SonrakiDozTarihi < bugun).OrderBy(a => a.SonrakiDozTarihi).ToList();

        return new AsiTakvimi(hayvan, gecmis, yaklasan, geciken);
    }

    // Üyenin hayvanını adıyla bulur (MCP: "Pamuk'un bir sonraki aşısı ne zaman?").
    public async Task<EvcilHayvan?> SahibinHayvaniniBulAsync(string sahipId, string hayvanAdi)
    {
        var ad = hayvanAdi.Trim().ToLower();
        return await _db.EvcilHayvanlar
            .Where(h => h.SahipId == sahipId && h.Ad.ToLower() == ad)
            .FirstOrDefaultAsync();
    }
}
