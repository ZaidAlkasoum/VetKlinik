using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye: randevu alma, randevularını listeleme ve iptal etme.
// Randevu kuralları (boş saat, çakışma, iptal) RandevuService'tedir; burada sadece servis çağrılır.
[Authorize(Roles = Roller.Uye)]
public class RandevularController : Controller
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevuServisi;
    private readonly TimeProvider _zaman;

    public RandevularController(AppDbContext db, RandevuService randevuServisi, TimeProvider zaman)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _zaman = zaman;
    }

    // GET: /Randevular
    public async Task<IActionResult> Index()
    {
        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvan!.SahipId == User.KullaniciId())
            .ToListAsync();

        var simdi = _zaman.GetLocalNow().DateTime;
        var model = new UyeRandevuListesiViewModel
        {
            Yaklasan = randevular.Where(r => r.Baslangic >= simdi).OrderBy(r => r.Baslangic).ToList(),
            Gecmis = randevular.Where(r => r.Baslangic < simdi).OrderByDescending(r => r.Baslangic).ToList(),
            Simdi = simdi
        };
        return View(model);
    }

    // GET: /Randevular/Details/5
    public async Task<IActionResult> Details(int id)
    {
        // Sadece kendi hayvanının randevusu: başka üyenin randevu numarası yazılırsa 404 döner
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == User.KullaniciId());
        if (randevu is null)
            return NotFound();

        ViewBag.IptalEdilebilir = UyeYardimcilari.IptalEdilebilir(randevu, _zaman.GetLocalNow().DateTime);
        return View(randevu);
    }

    // POST: /Randevular/Iptal/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, User.KullaniciId());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Randevular/Create?evcilHayvanId=5
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        var model = new UyeRandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0, // listede yoksa (başka üyenin hayvanıysa) hiçbiri seçili görünmez
            Tarih = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime).AddDays(1)
        };
        await SecenekleriDoldurAsync();
        return View(model);
    }

    // POST: /Randevular/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UyeRandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync();
            return View(model);
        }

        var talep = new RandevuTalebi(model.EvcilHayvanId, model.HizmetId, model.VeterinerId!.Value, model.Baslangic!.Value, model.SahipNotu);
        var sonuc = await _randevuServisi.RandevuOlusturAsync(talep, User.KullaniciId());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await SecenekleriDoldurAsync();
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
    }

    // Formdaki açılır listeler: üyenin kendi hayvanları ve aktif hizmetler
    private async Task SecenekleriDoldurAsync()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == User.KullaniciId())
            .OrderBy(h => h.Ad)
            .ToListAsync();
        var hizmetler = await _db.Hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem(h.Ad, h.Id.ToString()))
            .ToList();
        // Örn. "Genel Muayene (30 dk, ₺600,00)"
        ViewBag.Hizmetler = hizmetler
            .Select(h => new SelectListItem($"{h.Ad} ({h.SureDakika} dk, {h.Ucret:C})", h.Id.ToString()))
            .ToList();
    }
}
