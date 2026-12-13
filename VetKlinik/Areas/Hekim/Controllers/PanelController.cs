using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Hekim.Controllers;

// Hekim: "Bugün" sayfası. Günün randevuları, onay bekleyenler ve haftalık müsaitlik.
[Area("Hekim")]
[Authorize(Roles = Roller.Veteriner)]
public class PanelController : Controller
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public PanelController(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    // GET: /Hekim/Panel
    public async Task<IActionResult> Index()
    {
        // Giriş yapan kullanıcının hekim kaydı
        var hekim = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.KullaniciId == User.KullaniciId());
        if (hekim is null)
            return NotFound();

        var simdi = _zaman.GetLocalNow().DateTime;
        var bugun = simdi.Date;
        var yarin = bugun.AddDays(1);
        var haftaBasi = bugun.AddDays(-Gunler.Sira(bugun.DayOfWeek)); // bu haftanın pazartesi günü
        var haftaSonu = haftaBasi.AddDays(7);

        // Bugünün randevuları (reddedilen ve iptal edilenler hariç)
        var bugunkuRandevular = await _db.Randevular
            .AktifOlanlar()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == hekim.Id && r.Baslangic >= bugun && r.Baslangic < yarin)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();

        // Saati henüz gelmemiş, onay bekleyen randevular
        var onayBekleyenler = await _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == hekim.Id && r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > simdi)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();

        var model = new HekimPanelViewModel
        {
            Hekim = hekim,
            Bugun = DateOnly.FromDateTime(bugun),
            BugunkuRandevular = bugunkuRandevular,
            OnayBekleyenler = onayBekleyenler,
            BuHaftaTamamlanan = await _db.Randevular.CountAsync(r => r.VeterinerId == hekim.Id
                && r.Durum == RandevuDurumu.Tamamlandi && r.Baslangic >= haftaBasi && r.Baslangic < haftaSonu)
        };
        return View(model);
    }
}
