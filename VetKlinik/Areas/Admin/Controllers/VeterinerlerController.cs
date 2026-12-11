using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: veteriner hekimlerin CRUD işlemleri ve haftalık müsaitlik saatleri.
// Her hekimin "Veteriner" rolünde bir kullanıcı hesabı vardır; hekim eklenirken bu hesap da açılır.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly TimeProvider _zaman;

    public VeterinerlerController(AppDbContext db, UserManager<Kullanici> kullanicilar, TimeProvider zaman)
    {
        _db = db;
        _kullanicilar = kullanicilar;
        _zaman = zaman;
    }

    // GET: /Admin/Veterinerler
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // GET: /Admin/Veterinerler/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        var simdi = _zaman.GetLocalNow().DateTime;
        var model = new AdminVeterinerDetayViewModel
        {
            Veteriner = veteriner,

            // Pazartesiden pazara, aynı gün içinde saate göre sıralı
            Musaitlikler = veteriner.Musaitlikler
                .OrderBy(m => Gunler.Sira(m.Gun))
                .ThenBy(m => m.Baslangic)
                .ToList(),

            // Reddedilen ve iptal edilen randevular gösterilmez (AktifOlanlar)
            YaklasanRandevular = await _db.Randevular.AktifOlanlar()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == id && r.Baslangic >= simdi)
                .OrderBy(r => r.Baslangic)
                .Take(10)
                .ToListAsync(),

            // Müsaitlik ekleme formunun başlangıç değerleri
            YeniMusaitlik = new AdminMusaitlikViewModel
            {
                VeterinerId = veteriner.Id,
                Gun = DayOfWeek.Monday,
                Baslangic = new TimeOnly(9, 0),
                Bitis = new TimeOnly(17, 0)
            }
        };
        return View(model);
    }

    // GET: /Admin/Veterinerler/Create
    public async Task<IActionResult> Create()
    {
        var model = new VeterinerFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // POST: /Admin/Veterinerler/Create
    // Form bir view model'e bağlanır; böylece sadece formdaki alanlar alınır (fazladan alan gönderilemez).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        // Şifre sadece yeni hekimde zorunludur (düzenlemede boş bırakılırsa şifre değişmez).
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");

        if (model.SeciliHizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.SeciliHizmetIdleri), "En az bir hizmet seçmelisiniz.");

        if (await _db.Users.AnyAsync(k => k.Email == model.Eposta))
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        // Kullanıcı hesabı ve hekim kaydı birlikte oluşturulur: biri başarısız olursa hiçbiri kaydedilmez.
        await using var islem = await _db.Database.BeginTransactionAsync();

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon,
            EmailConfirmed = true
        };
        var sonuc = await _kullanicilar.CreateAsync(kullanici, model.Sifre!); // şifrenin boş olmadığı yukarıda kontrol edildi
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }
        await _kullanicilar.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Unvan = model.Unvan,
            Telefon = model.Telefon,
            Biyografi = model.Biyografi,
            Aktif = model.Aktif,
            KullaniciId = kullanici.Id,
            UzmanlikAlanlari = await _db.UzmanlikAlanlari.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync()
        };
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi haftalık müsaitlik saatlerini ekleyin; müsaitliği olmayan hekime randevu alınamaz.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // GET: /Admin/Veterinerler/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            Unvan = veteriner.Unvan,
            Telefon = veteriner.Telefon,
            Biyografi = veteriner.Biyografi,
            Aktif = veteriner.Aktif,
            Eposta = veteriner.Kullanici?.Email ?? string.Empty,
            SeciliUzmanlikIdleri = veteriner.UzmanlikAlanlari.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // POST: /Admin/Veterinerler/Edit/5
    // Not: E-posta (giriş adı) değiştirilemez; formdan gelen e-posta değeri kullanılmaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        if (model.SeciliHizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.SeciliHizmetIdleri), "En az bir hizmet seçmelisiniz.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        var veteriner = await _db.Veterinerler
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        var kullanici = await _kullanicilar.FindByIdAsync(veteriner.KullaniciId);
        if (kullanici is null)
            return NotFound();

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.Unvan = model.Unvan;
        veteriner.Telefon = model.Telefon;
        veteriner.Biyografi = model.Biyografi;
        veteriner.Aktif = model.Aktif;

        // Çoka-çok ilişkiler: eski seçimler temizlenir, formda işaretlenenler eklenir.
        var seciliUzmanliklar = await _db.UzmanlikAlanlari.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync();
        var seciliHizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync();

        veteriner.UzmanlikAlanlari.Clear();
        foreach (var uzmanlik in seciliUzmanliklar)
            veteriner.UzmanlikAlanlari.Add(uzmanlik);

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in seciliHizmetler)
            veteriner.Hizmetler.Add(hizmet);

        // Kullanıcı hesabındaki ad ve telefon da güncellenir (üst menüde ve profil sayfasında görünür).
        kullanici.AdSoyad = model.AdSoyad;
        kullanici.PhoneNumber = model.Telefon;

        // Şifre alanı doldurulduysa şifre sıfırlanır; boş bırakıldıysa eski şifre geçerli kalır.
        if (!string.IsNullOrWhiteSpace(model.Sifre))
        {
            var jeton = await _kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
            var sonuc = await _kullanicilar.ResetPasswordAsync(kullanici, jeton, model.Sifre);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);
                await SecenekleriDoldurAsync(model);
                return View(model);
            }
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{veteriner.AdSoyad} bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Veterinerler/Delete/5 (onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    // POST: /Admin/Veterinerler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return NotFound();

        // Randevusu olan hekim silinemez (veritabanında Restrict kuralı var); bunun yerine pasif yapılabilir.
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} adına randevular olduğu için silinemez. Hekimi düzenleyip pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        // Hekim kaydı ve giriş hesabı birlikte silinir. Hekim kaydı kullanıcı hesabına bağlı olduğu için (Restrict) önce o silinir.
        // Müsaitlikler ile uzmanlık ve hizmet bağlantıları veritabanında otomatik silinir (cascade).
        await using var islem = await _db.Database.BeginTransactionAsync();

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        var kullanici = await _kullanicilar.FindByIdAsync(veteriner.KullaniciId);
        if (kullanici is not null)
            await _kullanicilar.DeleteAsync(kullanici);

        await islem.CommitAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} ve giriş hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Veterinerler/MusaitlikEkle
    // Formdaki alanların adı "YeniMusaitlik.Gun" gibi olduğu için parametrenin adı da yeniMusaitlik'tir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(AdminMusaitlikViewModel yeniMusaitlik)
    {
        var veteriner = await _db.Veterinerler.FindAsync(yeniMusaitlik.VeterinerId);
        if (veteriner is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Müsaitlik eklenemedi: gün, başlangıç ve bitiş saatlerini eksiksiz giriniz.";
            return RedirectToAction(nameof(Details), new { id = veteriner.Id });
        }

        var hata = await MusaitlikHatasiAsync(yeniMusaitlik);
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Details), new { id = veteriner.Id });
        }

        _db.Musaitlikler.Add(new Musaitlik
        {
            VeterinerId = veteriner.Id,
            Gun = yeniMusaitlik.Gun,
            Baslangic = yeniMusaitlik.Baslangic,
            Bitis = yeniMusaitlik.Bitis
        });
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{Gunler.Ad(yeniMusaitlik.Gun)} {yeniMusaitlik.Baslangic:HH:mm} - {yeniMusaitlik.Bitis:HH:mm} müsaitliği eklendi.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // POST: /Admin/Veterinerler/MusaitlikSil/5
    // Müsaitliği silmek alınmış randevuları iptal etmez; sadece yeni randevu alınmasını engeller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await _db.Musaitlikler.FindAsync(id);
        if (musaitlik is null)
            return NotFound();

        _db.Musaitlikler.Remove(musaitlik);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{Gunler.Ad(musaitlik.Gun)} {musaitlik.Baslangic:HH:mm} - {musaitlik.Bitis:HH:mm} müsaitliği silindi.";
        return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
    }

    // Yeni müsaitliğin kurallara uyup uymadığını kontrol eder. Uygunsa null, değilse kullanıcıya gösterilecek nedeni döner.
    private async Task<string?> MusaitlikHatasiAsync(AdminMusaitlikViewModel yeni)
    {
        var gunAdi = Gunler.Ad(yeni.Gun);

        // 1) Saat aralığı geçerli mi?
        if (yeni.Bitis <= yeni.Baslangic)
            return "Bitiş saati başlangıç saatinden sonra olmalıdır.";

        // 2) Klinik o gün açık mı ve aralık kliniğin çalışma saatleri içinde mi?
        var klinik = await _db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == yeni.Gun);
        if (klinik is null || !klinik.Acik)
            return $"Klinik {gunAdi} günleri kapalı olduğu için bu güne müsaitlik eklenemez.";
        if (yeni.Baslangic < klinik.Acilis || yeni.Bitis > klinik.Kapanis)
            return $"Müsaitlik, kliniğin {gunAdi} çalışma saatleri ({klinik.Acilis:HH:mm} - {klinik.Kapanis:HH:mm}) içinde olmalıdır.";

        // 3) Hekimin aynı gündeki başka bir aralığıyla çakışıyor mu?
        // İki aralık çakışır: (yeniBaşlangıç < mevcutBitiş) ve (mevcutBaşlangıç < yeniBitiş)
        var cakisan = await _db.Musaitlikler
            .Where(m => m.VeterinerId == yeni.VeterinerId && m.Gun == yeni.Gun
                        && yeni.Baslangic < m.Bitis && m.Baslangic < yeni.Bitis)
            .FirstOrDefaultAsync();
        if (cakisan is not null)
            return $"Bu aralık, hekimin {gunAdi} {cakisan.Baslangic:HH:mm} - {cakisan.Bitis:HH:mm} müsaitliğiyle çakışıyor.";

        return null;
    }

    // Formdaki onay kutuları için tüm uzmanlık alanlarını ve hizmetleri yükler.
    private async Task SecenekleriDoldurAsync(VeterinerFormViewModel model)
    {
        model.UzmanlikAlanlari = await _db.UzmanlikAlanlari.OrderBy(u => u.Ad).ToListAsync();
        model.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
