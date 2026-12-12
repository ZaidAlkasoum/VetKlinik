using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye: kendi evcil hayvanlarının CRUD işlemleri ve aşı karnesi.
// Her sorgu "SahipId == giriş yapan üye" ile filtrelenir; başka üyenin hayvanı istenirse 404 döner.
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController : Controller
{
    // Fotoğraf için izin verilen dosya türleri ve en büyük boyut (2 MB)
    private static readonly string[] IzinVerilenUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long EnBuyukFotografBoyutu = 2 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly AsiService _asiServisi;
    private readonly IWebHostEnvironment _ortam;
    private readonly TimeProvider _zaman;

    public EvcilHayvanlarController(AppDbContext db, AsiService asiServisi, IWebHostEnvironment ortam, TimeProvider zaman)
    {
        _db = db;
        _asiServisi = asiServisi;
        _ortam = ortam;
        _zaman = zaman;
    }

    // GET: /EvcilHayvanlar
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == User.KullaniciId())
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var simdi = _zaman.GetLocalNow().DateTime;
        var kartlar = new List<UyeHayvanKartiViewModel>();
        foreach (var hayvan in hayvanlar)
        {
            var takvim = await _asiServisi.TakvimGetirAsync(hayvan.Id);
            var siradakiRandevu = await _db.Randevular
                .AktifOlanlar()
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvanId == hayvan.Id && r.Baslangic >= simdi)
                .OrderBy(r => r.Baslangic)
                .FirstOrDefaultAsync();

            kartlar.Add(new UyeHayvanKartiViewModel
            {
                Hayvan = hayvan,
                Yas = UyeYardimcilari.YasMetni(hayvan.DogumTarihi, DateOnly.FromDateTime(simdi)),
                SiradakiAsi = takvim?.Yaklasan.FirstOrDefault(),
                GecikenAsiSayisi = takvim?.Geciken.Count ?? 0,
                SiradakiRandevu = siradakiRandevu
            });
        }

        return View(kartlar);
    }

    // GET: /EvcilHayvanlar/Details/5 (aşı karnesi)
    public async Task<IActionResult> Details(int id)
    {
        // Önce hayvanın bu üyeye ait olduğu kontrol edilir, sonra aşı takvimi alınır.
        bool kendiHayvani = await _db.EvcilHayvanlar.AnyAsync(h => h.Id == id && h.SahipId == User.KullaniciId());
        if (!kendiHayvani)
            return NotFound();

        var takvim = await _asiServisi.TakvimGetirAsync(id);
        if (takvim is null)
            return NotFound();

        var bugun = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime);
        var model = new UyeHayvanDetayViewModel
        {
            Takvim = takvim,
            Randevular = await _db.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvanId == id)
                .OrderByDescending(r => r.Baslangic)
                .ToListAsync(),
            Yas = UyeYardimcilari.YasMetni(takvim.Hayvan.DogumTarihi, bugun),
            Bugun = bugun
        };
        return View(model);
    }

    // GET: /EvcilHayvanlar/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /EvcilHayvanlar/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UyeEvcilHayvanFormViewModel model)
    {
        FotografiDogrula(model.Fotograf);
        if (!ModelState.IsValid)
            return View(model);

        var hayvan = new EvcilHayvan
        {
            SahipId = User.KullaniciId() // sahip her zaman giriş yapan üyedir, formdan alınmaz
        };
        BilgileriAktar(model, hayvan);
        if (model.Fotograf is not null)
            hayvan.FotografYolu = await FotografiKaydetAsync(model.Fotograf);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} hayvanlarınıza eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /EvcilHayvanlar/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == User.KullaniciId());
        if (hayvan is null)
            return NotFound();

        var model = new UyeEvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };
        return View(model);
    }

    // POST: /EvcilHayvanlar/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, UyeEvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == User.KullaniciId());
        if (hayvan is null)
            return NotFound();

        FotografiDogrula(model.Fotograf);
        if (!ModelState.IsValid)
        {
            model.MevcutFotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        var eskiFotograf = hayvan.FotografYolu;
        BilgileriAktar(model, hayvan);
        if (model.Fotograf is not null)
            hayvan.FotografYolu = await FotografiKaydetAsync(model.Fotograf);
        else if (model.FotografiKaldir)
            hayvan.FotografYolu = null;

        await _db.SaveChangesAsync();

        // Fotoğraf değiştiyse veya kaldırıldıysa eski dosya silinir
        if (eskiFotograf != hayvan.FotografYolu)
            FotografiSil(eskiFotograf);

        TempData["Basari"] = $"{hayvan.Ad} için değişiklikler kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /EvcilHayvanlar/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == User.KullaniciId());
        if (hayvan is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        ViewBag.AsiKaydiSayisi = await _db.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == id);
        return View(hayvan);
    }

    // POST: /EvcilHayvanlar/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == User.KullaniciId());
        if (hayvan is null)
            return NotFound();

        // Hayvanın randevuları ve aşı kayıtları veritabanındaki "cascade" kuralıyla birlikte silinir.
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        FotografiSil(hayvan.FotografYolu);

        TempData["Basari"] = $"{hayvan.Ad} ve tüm kayıtları silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki bilgileri hayvan kaydına aktarır (ekleme ve düzenlemede ortak)
    private static void BilgileriAktar(UyeEvcilHayvanFormViewModel model, EvcilHayvan hayvan)
    {
        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
    }

    // Fotoğraf isteğe bağlıdır; seçildiyse türü ve boyutu kontrol edilir.
    private void FotografiDogrula(IFormFile? fotograf)
    {
        if (fotograf is null)
            return;

        var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
        if (!IzinVerilenUzantilar.Contains(uzanti))
            ModelState.AddModelError(nameof(UyeEvcilHayvanFormViewModel.Fotograf), "Sadece .jpg, .jpeg, .png veya .webp uzantılı fotoğraf yükleyebilirsiniz.");
        else if (fotograf.Length > EnBuyukFotografBoyutu)
            ModelState.AddModelError(nameof(UyeEvcilHayvanFormViewModel.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
    }

    // Fotoğrafı wwwroot/uploads/hayvanlar klasörüne benzersiz bir adla kaydeder ve sayfada kullanılacak yolu döndürür.
    private async Task<string> FotografiKaydetAsync(IFormFile fotograf)
    {
        var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor); // klasör yoksa oluşturur

        // Kullanıcının verdiği dosya adı kullanılmaz; çakışma ve güvenlik sorunu olmasın diye yeni ad üretilir.
        var dosyaAdi = $"{Guid.NewGuid()}{Path.GetExtension(fotograf.FileName).ToLowerInvariant()}";
        using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
        {
            await fotograf.CopyToAsync(akis);
        }
        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void FotografiSil(string? fotografYolu)
    {
        if (string.IsNullOrEmpty(fotografYolu))
            return;

        // Sadece dosya adı alınır; böylece uploads/hayvanlar klasörünün dışındaki bir dosya asla silinmez.
        var tamYol = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar", Path.GetFileName(fotografYolu));
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }
}
