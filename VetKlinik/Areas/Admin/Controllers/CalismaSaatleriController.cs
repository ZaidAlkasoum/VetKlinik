using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: kliniğin haftalık çalışma saatleri.
// Haftanın her günü için tek bir kayıt vardır (7 kayıt); günler eklenip silinmez, sadece düzenlenir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class CalismaSaatleriController : Controller
{
    private readonly AppDbContext _db;

    public CalismaSaatleriController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/CalismaSaatleri
    public async Task<IActionResult> Index()
    {
        // Haftayı pazartesiden başlatmak için sıralama veritabanından okuduktan sonra yapılır.
        var gunler = (await _db.CalismaSaatleri.ToListAsync())
            .OrderBy(c => Gunler.Sira(c.Gun))
            .ToList();
        return View(gunler);
    }

    // GET: /Admin/CalismaSaatleri/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var calismaSaati = await _db.CalismaSaatleri.FindAsync(id);
        if (calismaSaati is null)
            return NotFound();
        return View(calismaSaati);
    }

    // POST: /Admin/CalismaSaatleri/Edit/5
    // Gün formdan alınmaz (değiştirilemez); sadece açık/kapalı bilgisi ve saatler güncellenir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Acik,Acilis,Kapanis")] CalismaSaati calismaSaati)
    {
        if (id != calismaSaati.Id)
            return NotFound();

        var mevcut = await _db.CalismaSaatleri.FindAsync(id);
        if (mevcut is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            calismaSaati.Gun = mevcut.Gun; // sayfa başlığında doğru günün adı görünsün
            return View(calismaSaati);
        }

        mevcut.Acik = calismaSaati.Acik;
        mevcut.Acilis = calismaSaati.Acilis;
        mevcut.Kapanis = calismaSaati.Kapanis;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{Gunler.Ad(mevcut.Gun)} günü çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
