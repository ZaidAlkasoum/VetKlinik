using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: kliniğin sunduğu hizmetlerin CRUD işlemleri (süre ve ücretleriyle birlikte).
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly AppDbContext _db;

    public HizmetlerController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/Hizmetler
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // GET: /Admin/Hizmetler/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    // GET: /Admin/Hizmetler/Create
    public IActionResult Create()
    {
        return View(new Hizmet());
    }

    // POST: /Admin/Hizmetler/Create
    // [Bind] sadece formdaki alanların modele aktarılmasını sağlar (fazladan alan gönderilmesini engeller).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(hizmet);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Hizmetler/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();
        return View(hizmet);
    }

    // POST: /Admin/Hizmetler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return NotFound();

        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad && h.Id != id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(hizmet);

        var mevcut = await _db.Hizmetler.FindAsync(id);
        if (mevcut is null)
            return NotFound();

        // Not: Mevcut randevuların süre ve ücreti değişmez; randevu anında kopyalanmışlardır.
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.Aktif = hizmet.Aktif;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Hizmetler/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    // POST: /Admin/Hizmetler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevusu olan hizmet silinemez (veritabanında Restrict kuralı var); bunun yerine pasif yapılabilir.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine ait randevular olduğu için silinemez. Hizmeti düzenleyip pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}
