using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye olma, giriş, çıkış ve profil (MCP erişim anahtarı) işlemleri.
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly SignInManager<Kullanici> _girisYoneticisi;
    private readonly McpAnahtarService _anahtarServisi;

    public HesapController(UserManager<Kullanici> kullanicilar, SignInManager<Kullanici> girisYoneticisi, McpAnahtarService anahtarServisi)
    {
        _kullanicilar = kullanicilar;
        _girisYoneticisi = girisYoneticisi;
        _anahtarServisi = anahtarServisi;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Sadece kendi sitemizdeki bir adrese geri dön (açık yönlendirme saldırısını önler)
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var kullanici = await _kullanicilar.FindByEmailAsync(model.Eposta);
        return await RolunSayfasinaYonlendir(kullanici!);
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await _kullanicilar.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        // Kayıt olan herkes "Üye" (hayvan sahibi) rolündedir.
        await _kullanicilar.AddToRoleAsync(kullanici, Roller.Uye);
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        TempData["Basari"] = "Hoş geldiniz! Önce evcil hayvanınızı ekleyin, sonra randevu alabilirsiniz.";
        return RedirectToAction("Create", "EvcilHayvanlar");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi()
    {
        return View();
    }

    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await _kullanicilar.GetUserAsync(User);
        if (kullanici is null)
            return NotFound();

        var model = new ProfilViewModel
        {
            AdSoyad = kullanici.AdSoyad,
            Eposta = kullanici.Email ?? string.Empty,
            Telefon = kullanici.PhoneNumber,
            Roller = await _kullanicilar.GetRolesAsync(kullanici),
            McpAnahtariVar = kullanici.McpAnahtarOzeti is not null,
            McpAnahtarTarihi = kullanici.McpAnahtarTarihi,
            McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp"
        };
        return View(model);
    }

    // MCP istemcisinde kullanılacak yeni erişim anahtarı üretir. Anahtar sadece bir kez gösterilir.
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur()
    {
        var anahtar = await _anahtarServisi.YeniAnahtarOlusturAsync(User.KullaniciId());
        TempData["YeniAnahtar"] = anahtar;
        TempData["Basari"] = "Yeni erişim anahtarınız oluşturuldu. Bu sayfadan ayrılmadan kopyalayın; tekrar gösterilmeyecek.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        await _anahtarServisi.AnahtariSilAsync(User.KullaniciId());
        TempData["Basari"] = "Erişim anahtarınız silindi. Bu anahtarı kullanan MCP istemcileri artık bağlanamaz.";
        return RedirectToAction(nameof(Profil));
    }

    private async Task<IActionResult> RolunSayfasinaYonlendir(Kullanici kullanici)
    {
        if (await _kullanicilar.IsInRoleAsync(kullanici, Roller.Admin))
            return RedirectToAction("Index", "Panel", new { area = "Admin" });
        if (await _kullanicilar.IsInRoleAsync(kullanici, Roller.Veteriner))
            return RedirectToAction("Index", "Panel", new { area = "Hekim" });
        return RedirectToAction("Index", "EvcilHayvanlar");
    }
}
