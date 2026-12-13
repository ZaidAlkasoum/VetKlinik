using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Hekim.Controllers;

// Hekim: kendi randevularını listeleme, onaylama, reddetme, muayene notu ve aşı kaydı girme.
// Her sorgu "randevunun hekimi == giriş yapan kullanıcı" ile filtrelenir; başka hekimin randevusu istenirse 404 döner.
[Area("Hekim")]
[Authorize(Roles = Roller.Veteriner)]
public class RandevularController : Controller
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevuServisi;
    private readonly AsiService _asiServisi;
    private readonly TimeProvider _zaman;

    public RandevularController(AppDbContext db, RandevuService randevuServisi, AsiService asiServisi, TimeProvider zaman)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
        _zaman = zaman;
    }

    // GET: /Hekim/Randevular?durum=Bekliyor
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var hekim = await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == User.KullaniciId());
        if (hekim is null)
            return NotFound();

        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == hekim.Id);

        if (durum.HasValue)
        {
            // Durum seçildiyse o durumdaki tüm randevular
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }
        else
        {
            // Varsayılan: bugünden itibaren tüm randevular
            var bugun = _zaman.GetLocalNow().DateTime.Date;
            sorgu = sorgu.Where(r => r.Baslangic >= bugun);
        }

        var model = new HekimRandevuListesiViewModel
        {
            Durum = durum,
            Randevular = await sorgu.OrderBy(r => r.Baslangic).ToListAsync()
        };
        return View(model);
    }

    // GET: /Hekim/Randevular/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == User.KullaniciId());
        if (randevu is null)
            return NotFound();

        var takvim = await _asiServisi.TakvimGetirAsync(randevu.EvcilHayvanId);
        if (takvim is null)
            return NotFound();

        var bugun = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime);
        var model = new HekimRandevuDetayViewModel
        {
            Randevu = randevu,
            Takvim = takvim,
            HayvanYasi = UyeYardimcilari.YasMetni(randevu.EvcilHayvan!.DogumTarihi, bugun),
            // Aynı kural RandevuService.MuayeneNotuKaydetAsync'te de kontrol edilir
            MuayeneNotuGirilebilir = randevu.Durum == RandevuDurumu.Tamamlandi
                || (randevu.Durum == RandevuDurumu.Onaylandi && DateOnly.FromDateTime(randevu.Baslangic) <= bugun),
            MuayeneNotu = randevu.MuayeneNotu // tamamlanmış randevuda mevcut not formda düzenlenir
        };
        return View(model);
    }

    // POST: /Hekim/Randevular/Onayla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? returnUrl)
    {
        var sonuc = await _randevuServisi.OnaylaAsync(id, User.KullaniciId(), yonetici: false);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;

        // Sadece kendi sitemizdeki bir adrese geri dön (açık yönlendirme saldırısını önler)
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Hekim/Randevular/Reddet/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? retNedeni)
    {
        // Veritabanındaki sütun en fazla 500 karakter alır (formda da aynı sınır var)
        if (retNedeni != null && retNedeni.Length > 500)
        {
            TempData["Hata"] = "Ret nedeni en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var sonuc = await _randevuServisi.ReddetAsync(id, User.KullaniciId(), yonetici: false, retNedeni);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Hekim/Randevular/MuayeneNotu/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
    {
        // Veritabanındaki sütun en fazla 2000 karakter alır (formda da aynı sınır var)
        if (muayeneNotu != null && muayeneNotu.Length > 2000)
        {
            TempData["Hata"] = "Muayene notu en fazla 2000 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Boş not kontrolü serviste yapılır
        var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(id, User.KullaniciId(), yonetici: false, muayeneNotu ?? string.Empty);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Hekim/Randevular/AsiEkle/5 (5 = randevu numarası)
    public async Task<IActionResult> AsiEkle(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == User.KullaniciId());
        if (randevu is null)
            return NotFound();

        ViewBag.Randevu = randevu;
        return View(new AsiKaydi { YapilmaTarihi = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime) });
    }

    // POST: /Hekim/Randevular/AsiEkle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int id, [Bind("AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asiKaydi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == User.KullaniciId());
        if (randevu is null)
            return NotFound();

        // Hayvan ve hekim formdan alınmaz; randevudan sunucuda atanır
        ModelState.Remove(nameof(AsiKaydi.EvcilHayvanId));
        if (!ModelState.IsValid)
        {
            ViewBag.Randevu = randevu;
            return View(asiKaydi);
        }

        asiKaydi.EvcilHayvanId = randevu.EvcilHayvanId;
        asiKaydi.VeterinerId = randevu.VeterinerId;
        _db.AsiKayitlari.Add(asiKaydi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{asiKaydi.AsiAdi}\" aşısı karneye eklendi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
