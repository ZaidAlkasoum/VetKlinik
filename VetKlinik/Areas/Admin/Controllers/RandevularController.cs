using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: tüm randevuların listesi, ekleme, düzenleme, silme ve onay / ret / muayene notu işlemleri.
// Müsaitlik, çakışma ve onay kuralları RandevuService içindedir; burada tekrar yazılmaz.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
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

    // GET: /Admin/Randevular?durum=Bekliyor&tarih=2026-12-03&veterinerId=1
    public async Task<IActionResult> Index(RandevuDurumu? durum, DateOnly? tarih, int? veterinerId)
    {
        IQueryable<Randevu> sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);

        // Her filtre sadece seçildiyse sorguya eklenir.
        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        if (tarih.HasValue)
        {
            var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic >= gunBasi && r.Baslangic < gunSonu);
        }

        if (veterinerId.HasValue)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);

        var model = new AdminRandevuListeViewModel
        {
            Durum = durum,
            Tarih = tarih,
            VeterinerId = veterinerId,
            Simdi = _zaman.GetLocalNow().DateTime,
            Randevular = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync(),
            Veterinerler = await _db.Veterinerler
                .OrderBy(v => v.AdSoyad)
                .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString()))
                .ToListAsync()
        };
        return View(model);
    }

    // GET: /Admin/Randevular/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        return View(randevu);
    }

    // GET: /Admin/Randevular/Create (evcilHayvanId verilirse o hayvan seçili gelir)
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        var model = new AdminRandevuFormViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            Baslangic = DateTime.Today.AddDays(1).AddHours(10) // öneri: yarın 10:00
        };
        await SecenekleriHazirlaAsync(model);
        return View(model);
    }

    // POST: /Admin/Randevular/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminRandevuFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // yonetici: true → admin, herhangi bir üyenin hayvanı için randevu oluşturabilir.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(model.TalebeCevir(), User.KullaniciId(), yonetici: true);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu oluşturuldu ve onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }

            // Uygunluk hatası (müsaitlik, çalışma saati, çakışma) formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await SecenekleriHazirlaAsync(model);
        return View(model);
    }

    // GET: /Admin/Randevular/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu is null)
            return NotFound();

        var model = new AdminRandevuFormViewModel
        {
            Id = randevu.Id,
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Baslangic = randevu.Baslangic,
            SahipNotu = randevu.SahipNotu,
            Durum = randevu.Durum,
            RetNedeni = randevu.RetNedeni,
            MuayeneNotu = randevu.MuayeneNotu
        };
        await SecenekleriHazirlaAsync(model);
        return View(model);
    }

    // POST: /Admin/Randevular/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, AdminRandevuFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        if (ModelState.IsValid)
        {
            // Saat, hekim, hizmet veya hayvan değiştiyse servis uygunluğu yeniden kontrol eder.
            var sonuc = await _randevuServisi.RandevuGuncelleAsync(id, model.TalebeCevir(), model.Durum, model.MuayeneNotu, model.RetNedeni);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await SecenekleriHazirlaAsync(model);
        return View(model);
    }

    // GET: /Admin/Randevular/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        return View(randevu);
    }

    // POST: /Admin/Randevular/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu is null)
            return NotFound();

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Randevular/Onayla/5 (yönetim panelinden de çağrılır; returnUrl ile o sayfaya döner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? returnUrl)
    {
        var sonuc = await _randevuServisi.OnaylaAsync(id, User.KullaniciId(), yonetici: true);
        SonucuBildir(sonuc);
        return GeriDon(id, returnUrl);
    }

    // POST: /Admin/Randevular/Reddet/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? retNedeni, string? returnUrl)
    {
        var sonuc = await _randevuServisi.ReddetAsync(id, User.KullaniciId(), true, retNedeni);
        SonucuBildir(sonuc);
        return GeriDon(id, returnUrl);
    }

    // POST: /Admin/Randevular/MuayeneNotu/5 (not kaydedilince randevu "Tamamlandı" olur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(id, User.KullaniciId(), true, muayeneNotu);
        SonucuBildir(sonuc);
        return RedirectToAction(nameof(Details), new { id });
    }

    // Servisin döndürdüğü sonucu sayfanın üstündeki başarı veya hata mesajına yazar.
    private void SonucuBildir(IslemSonucu sonuc)
    {
        if (sonuc.Basarili)
            TempData["Basari"] = sonuc.Mesaj;
        else
            TempData["Hata"] = sonuc.Mesaj;
    }

    // Sadece kendi sitemizdeki bir adrese geri döner (açık yönlendirme saldırısını önler); yoksa randevu detayına gider.
    private IActionResult GeriDon(int id, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    // Formdaki seçim kutuları. Pasif hizmet ve hekimler yeni randevuda seçilemez;
    // ama düzenlenen randevuda zaten seçili olan pasif kayıt listede kalır.
    private async Task SecenekleriHazirlaAsync(AdminRandevuFormViewModel model)
    {
        model.Hayvanlar = await _db.EvcilHayvanlar
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem(h.Ad + " – " + h.Sahip!.AdSoyad, h.Id.ToString()))
            .ToListAsync();

        // Ücret "C" biçimiyle (₺600,00) yazıldığı için metin veritabanından geldikten sonra oluşturulur.
        var hizmetler = await _db.Hizmetler
            .Where(h => h.Aktif || h.Id == model.HizmetId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        model.Hizmetler = hizmetler
            .Select(h => new SelectListItem($"{h.Ad} ({h.SureDakika} dk, {h.Ucret:C})", h.Id.ToString()))
            .ToList();

        model.Veterinerler = await _db.Veterinerler
            .Where(v => v.Aktif || v.Id == model.VeterinerId)
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString()))
            .ToListAsync();
    }
}
