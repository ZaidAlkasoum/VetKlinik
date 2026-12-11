using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: hekimlerin uzmanlık alanlarının CRUD işlemleri (küçük hayvan, cerrahi, dermatoloji vb.).
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikAlanlariController : Controller
{
    private readonly AppDbContext _db;

    public UzmanlikAlanlariController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/UzmanlikAlanlari
    public async Task<IActionResult> Index()
    {
        var uzmanlikAlanlari = await _db.UzmanlikAlanlari
            .Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(uzmanlikAlanlari);
    }

    // GET: /Admin/UzmanlikAlanlari/Create
    public IActionResult Create()
    {
        return View(new UzmanlikAlani());
    }

    // POST: /Admin/UzmanlikAlanlari/Create
    // [Bind] sadece formdaki alanların modele aktarılmasını sağlar (fazladan alan gönderilmesini engeller).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad")] UzmanlikAlani uzmanlikAlani)
    {
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == uzmanlikAlani.Ad))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu adla bir uzmanlık alanı zaten var.");

        if (!ModelState.IsValid)
            return View(uzmanlikAlani);

        _db.UzmanlikAlanlari.Add(uzmanlikAlani);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{uzmanlikAlani.Ad}\" uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/UzmanlikAlanlari/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlikAlani = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlikAlani is null)
            return NotFound();
        return View(uzmanlikAlani);
    }

    // POST: /Admin/UzmanlikAlanlari/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad")] UzmanlikAlani uzmanlikAlani)
    {
        if (id != uzmanlikAlani.Id)
            return NotFound();

        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == uzmanlikAlani.Ad && u.Id != id))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu adla bir uzmanlık alanı zaten var.");

        if (!ModelState.IsValid)
            return View(uzmanlikAlani);

        var mevcut = await _db.UzmanlikAlanlari.FindAsync(id);
        if (mevcut is null)
            return NotFound();

        mevcut.Ad = uzmanlikAlani.Ad;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{uzmanlikAlani.Ad}\" uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/UzmanlikAlanlari/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        // Onay sayfasında bu uzmanlığa sahip hekimler listelenir.
        var uzmanlikAlani = await _db.UzmanlikAlanlari
            .Include(u => u.Veterinerler)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlikAlani is null)
            return NotFound();
        return View(uzmanlikAlani);
    }

    // POST: /Admin/UzmanlikAlanlari/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uzmanlikAlani = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlikAlani is null)
            return NotFound();

        // Hekimlerle olan bağlantılar (VeterinerUzmanliklari tablosu) veritabanında otomatik silinir (cascade).
        // Hekimlerin kendisi silinmez.
        _db.UzmanlikAlanlari.Remove(uzmanlikAlani);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{uzmanlikAlani.Ad}\" uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
