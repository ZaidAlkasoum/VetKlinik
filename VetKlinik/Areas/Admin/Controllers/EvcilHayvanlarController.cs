using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: klinikteki tüm evcil hayvanlar (sahipleriyle birlikte). Aşı takvimi AsiService'ten okunur.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class EvcilHayvanlarController : Controller
{
    private readonly AppDbContext _db;
    private readonly AsiService _asiServisi;
    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly IWebHostEnvironment _ortam;

    public EvcilHayvanlarController(AppDbContext db, AsiService asiServisi, UserManager<Kullanici> kullanicilar, IWebHostEnvironment ortam)
    {
        _db = db;
        _asiServisi = asiServisi;
        _kullanicilar = kullanicilar;
        _ortam = ortam;
    }

    // GET: /Admin/EvcilHayvanlar?arama=pamuk
    public async Task<IActionResult> Index(string? arama)
    {
        IQueryable<EvcilHayvan> sorgu = _db.EvcilHayvanlar.Include(h => h.Sahip);

        // Hayvan adında, sahibin adında veya e-postasında geçen kayıtlar (büyük/küçük harf fark etmez).
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(aranan)
                                     || h.Sahip!.AdSoyad.Contains(aranan)
                                     || h.Sahip!.Email!.Contains(aranan));
        }

        var model = new AdminEvcilHayvanListeViewModel
        {
            Arama = arama,
            Hayvanlar = await sorgu.OrderBy(h => h.Ad).ToListAsync()
        };
        return View(model);
    }

    // GET: /Admin/EvcilHayvanlar/Details/5
    public async Task<IActionResult> Details(int id)
    {
        // Hayvan, sahibi ve aşı kayıtları tek seferde servisten gelir.
        var takvim = await _asiServisi.TakvimGetirAsync(id);
        if (takvim is null)
            return NotFound();

        var model = new AdminEvcilHayvanDetayViewModel
        {
            Hayvan = takvim.Hayvan,
            AsiGecmisi = takvim.Gecmis,
            YaklasanDozlar = takvim.Yaklasan,
            GecikenDozlar = takvim.Geciken,
            Randevular = await _db.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvanId == id)
                .OrderByDescending(r => r.Baslangic)
                .ToListAsync()
        };
        return View(model);
    }

    // GET: /Admin/EvcilHayvanlar/Create
    public async Task<IActionResult> Create()
    {
        await SahipSecenekleriniHazirlaAsync();
        return View();
    }

    // POST: /Admin/EvcilHayvanlar/Create
    // Admin fotoğraf yüklemez; fotoğrafı sahibi kendi sayfasından ekler.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan hayvan)
    {
        await SahibiKontrolEtAsync(hayvan.SahipId);

        if (!ModelState.IsValid)
        {
            await SahipSecenekleriniHazirlaAsync();
            return View(hayvan);
        }

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hayvan.Ad}\" eklendi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    // GET: /Admin/EvcilHayvanlar/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
            return NotFound();

        await SahipSecenekleriniHazirlaAsync();
        return View(hayvan);
    }

    // POST: /Admin/EvcilHayvanlar/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan hayvan)
    {
        if (id != hayvan.Id)
            return NotFound();

        await SahibiKontrolEtAsync(hayvan.SahipId);

        if (!ModelState.IsValid)
        {
            await SahipSecenekleriniHazirlaAsync();
            return View(hayvan);
        }

        var mevcut = await _db.EvcilHayvanlar.FindAsync(id);
        if (mevcut is null)
            return NotFound();

        // Sadece formdaki alanlar kopyalanır; fotoğraf yolu (FotografYolu) olduğu gibi kalır.
        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;
        mevcut.SahipId = hayvan.SahipId;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{mevcut.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/EvcilHayvanlar/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        // Hayvan silinince randevuları ve aşı kayıtları da silinir (cascade); bu sayılar önceden gösterilir.
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        ViewBag.AsiKaydiSayisi = await _db.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == id);
        return View(hayvan);
    }

    // POST: /Admin/EvcilHayvanlar/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
            return NotFound();

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        // Fotoğraf dosyası wwwroot altında durur (örn. /uploads/abc.jpg); varsa o da silinir.
        if (!string.IsNullOrEmpty(hayvan.FotografYolu))
        {
            var dosyaYolu = Path.Combine(_ortam.WebRootPath, hayvan.FotografYolu.TrimStart('/'));
            if (System.IO.File.Exists(dosyaYolu))
                System.IO.File.Delete(dosyaYolu);
        }

        TempData["Basari"] = $"\"{hayvan.Ad}\" ve tüm kayıtları silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Sahip seçim kutusu: sadece "Üye" rolündeki kullanıcılar listelenir.
    private async Task SahipSecenekleriniHazirlaAsync()
    {
        var uyeler = await _kullanicilar.GetUsersInRoleAsync(Roller.Uye);
        ViewBag.Sahipler = uyeler
            .OrderBy(u => u.AdSoyad)
            .Select(u => new SelectListItem($"{u.AdSoyad} ({u.Email})", u.Id))
            .ToList();
    }

    // Formdaki liste elle değiştirilip admin veya hekim hesabı gönderilirse kaydı engeller.
    private async Task SahibiKontrolEtAsync(string? sahipId)
    {
        if (string.IsNullOrEmpty(sahipId))
            return; // boş seçim zaten "zorunlu alan" hatası verir

        var kullanici = await _kullanicilar.FindByIdAsync(sahipId);
        if (kullanici is null || !await _kullanicilar.IsInRoleAsync(kullanici, Roller.Uye))
            ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Hayvanın sahibi listedeki üyelerden biri olmalıdır.");
    }
}
