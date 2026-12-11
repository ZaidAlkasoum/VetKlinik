using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: sistemdeki tüm kullanıcıların listesi (sadece görüntüleme, ad veya e-posta ile arama).
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KullanicilarController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public KullanicilarController(AppDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    // GET: /Admin/Kullanicilar?arama=deniz
    public async Task<IActionResult> Index(string? arama)
    {
        IQueryable<Kullanici> sorgu = _db.Users.Include(k => k.EvcilHayvanlar);

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim();
            sorgu = sorgu.Where(k => k.AdSoyad.Contains(aranan) || (k.Email != null && k.Email.Contains(aranan)));
        }

        var kullanicilar = await sorgu.OrderBy(k => k.AdSoyad).ToListAsync();

        var model = new AdminKullanicilarViewModel { Arama = arama };
        foreach (var kullanici in kullanicilar)
        {
            model.Kullanicilar.Add(new AdminKullaniciSatiri
            {
                AdSoyad = kullanici.AdSoyad,
                Eposta = kullanici.Email,
                Telefon = kullanici.PhoneNumber,
                Roller = await _kullanicilar.GetRolesAsync(kullanici), // her kullanıcı için ayrı sorgu; küçük bir liste için yeterli
                EvcilHayvanSayisi = kullanici.EvcilHayvanlar.Count
            });
        }

        return View(model);
    }
}
