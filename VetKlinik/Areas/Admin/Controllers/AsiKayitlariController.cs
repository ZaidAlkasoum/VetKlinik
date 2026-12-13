using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: evcil hayvanların aşı kayıtları (ekleme, düzenleme, silme).
// Tarih kuralları AsiKaydi modelindeki Validate metodunda kontrol edilir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class AsiKayitlariController : Controller
{
    private readonly AppDbContext _db;

    public AsiKayitlariController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/AsiKayitlari?evcilHayvanId=3
    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        IQueryable<AsiKaydi> sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(a => a.Veteriner);

        if (evcilHayvanId.HasValue)
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);

        var kayitlar = await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();

        var model = new AdminAsiKaydiListeViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            Kayitlar = kayitlar,
            // Her hayvanın her aşısı için en son yapılan doz; eski dozların "sonraki doz" tarihi artık geçerli değildir.
            SonDozIdleri = kayitlar
                .GroupBy(a => new { a.EvcilHayvanId, Ad = a.AsiAdi.Trim().ToLower() })
                .Select(g => g.OrderByDescending(a => a.YapilmaTarihi).First().Id)
                .ToHashSet(),
            Hayvanlar = await HayvanSecenekleriAsync()
        };
        return View(model);
    }

    // GET: /Admin/AsiKayitlari/Create?evcilHayvanId=3 (hayvan verilirse seçili gelir)
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        var asiKaydi = new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId ?? 0, // 0: henüz seçilmedi
            YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
        };
        await SecenekleriHazirlaAsync();
        return View(asiKaydi);
    }

    // POST: /Admin/AsiKayitlari/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar,VeterinerId")] AsiKaydi asiKaydi)
    {
        await SecimleriKontrolEtAsync(asiKaydi);

        if (!ModelState.IsValid)
        {
            await SecenekleriHazirlaAsync();
            return View(asiKaydi);
        }

        _db.AsiKayitlari.Add(asiKaydi);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{asiKaydi.AsiAdi}\" aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = asiKaydi.EvcilHayvanId });
    }

    // GET: /Admin/AsiKayitlari/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var asiKaydi = await _db.AsiKayitlari.FindAsync(id);
        if (asiKaydi is null)
            return NotFound();

        await SecenekleriHazirlaAsync();
        return View(asiKaydi);
    }

    // POST: /Admin/AsiKayitlari/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar,VeterinerId")] AsiKaydi asiKaydi)
    {
        if (id != asiKaydi.Id)
            return NotFound();

        await SecimleriKontrolEtAsync(asiKaydi);

        if (!ModelState.IsValid)
        {
            await SecenekleriHazirlaAsync();
            return View(asiKaydi);
        }

        var mevcut = await _db.AsiKayitlari.FindAsync(id);
        if (mevcut is null)
            return NotFound();

        mevcut.EvcilHayvanId = asiKaydi.EvcilHayvanId;
        mevcut.AsiAdi = asiKaydi.AsiAdi;
        mevcut.YapilmaTarihi = asiKaydi.YapilmaTarihi;
        mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;
        mevcut.Notlar = asiKaydi.Notlar;
        mevcut.VeterinerId = asiKaydi.VeterinerId;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{mevcut.AsiAdi}\" aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = mevcut.EvcilHayvanId });
    }

    // GET: /Admin/AsiKayitlari/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var asiKaydi = await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(a => a.Veteriner)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (asiKaydi is null)
            return NotFound();

        return View(asiKaydi);
    }

    // POST: /Admin/AsiKayitlari/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asiKaydi = await _db.AsiKayitlari.FindAsync(id);
        if (asiKaydi is null)
            return NotFound();

        _db.AsiKayitlari.Remove(asiKaydi);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{asiKaydi.AsiAdi}\" aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = asiKaydi.EvcilHayvanId });
    }

    // Seçilen hayvan ve hekim veritabanında gerçekten var mı? (Form elle değiştirilirse diye)
    private async Task SecimleriKontrolEtAsync(AsiKaydi asiKaydi)
    {
        if (!await _db.EvcilHayvanlar.AnyAsync(h => h.Id == asiKaydi.EvcilHayvanId))
            ModelState.AddModelError(nameof(AsiKaydi.EvcilHayvanId), "Listeden bir evcil hayvan seçin.");

        if (asiKaydi.VeterinerId.HasValue && !await _db.Veterinerler.AnyAsync(v => v.Id == asiKaydi.VeterinerId))
            ModelState.AddModelError(nameof(AsiKaydi.VeterinerId), "Listeden bir hekim seçin.");
    }

    // Form sayfalarındaki seçim kutuları (hayvanlar ve hekimler).
    private async Task SecenekleriHazirlaAsync()
    {
        ViewBag.Hayvanlar = await HayvanSecenekleriAsync();
        ViewBag.Veterinerler = await _db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString()))
            .ToListAsync();
    }

    // Hayvan seçenekleri "Pamuk – Deniz Arslan" biçiminde (aynı adlı hayvanlar sahibinden ayırt edilir).
    private async Task<List<SelectListItem>> HayvanSecenekleriAsync()
    {
        return await _db.EvcilHayvanlar
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem(h.Ad + " – " + h.Sahip!.AdSoyad, h.Id.ToString()))
            .ToListAsync();
    }
}
