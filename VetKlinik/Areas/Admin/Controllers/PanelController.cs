using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin ana sayfası (Özet): günün sayıları, onay bekleyen randevular ve bugünün randevuları.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly TimeProvider _zaman;

    public PanelController(AppDbContext db, UserManager<Kullanici> kullanicilar, TimeProvider zaman)
    {
        _db = db;
        _kullanicilar = kullanicilar;
        _zaman = zaman;
    }

    // GET: /Admin/Panel
    public async Task<IActionResult> Index()
    {
        var simdi = _zaman.GetLocalNow().DateTime;
        var bugun = simdi.Date;
        var yarin = bugun.AddDays(1);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        var sonrakiAyBasi = ayBasi.AddMonths(1);

        var model = new AdminPanelViewModel
        {
            Bugun = DateOnly.FromDateTime(bugun),

            // Reddedilen ve iptal edilen randevular sayılmaz (AktifOlanlar)
            BugunkuRandevuSayisi = await _db.Randevular.AktifOlanlar()
                .CountAsync(r => r.Baslangic >= bugun && r.Baslangic < yarin),

            OnayBekleyenSayisi = await _db.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.Baslangic >= simdi),

            EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),

            UyeSayisi = (await _kullanicilar.GetUsersInRoleAsync(Roller.Uye)).Count,

            // Ciro sadece tamamlanan randevulardan hesaplanır
            BuAyCiro = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.Baslangic >= ayBasi && r.Baslangic < sonrakiAyBasi)
                .SumAsync(r => r.Ucret),

            OnayBekleyenRandevular = await _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.Baslangic >= simdi)
                .OrderBy(r => r.Baslangic)
                .Take(10)
                .ToListAsync(),

            BugununRandevulari = await _db.Randevular.AktifOlanlar()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Baslangic >= bugun && r.Baslangic < yarin)
                .OrderBy(r => r.Baslangic)
                .ToListAsync()
        };

        return View(model);
    }
}
