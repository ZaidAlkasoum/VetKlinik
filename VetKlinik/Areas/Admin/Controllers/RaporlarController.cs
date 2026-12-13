using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: hizmet türüne göre randevu sayısı ve ciro raporu. Hesaplama RaporService'te (LINQ GroupBy) yapılır.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : Controller
{
    private readonly RaporService _raporServisi;

    public RaporlarController(RaporService raporServisi)
    {
        _raporServisi = raporServisi;
    }

    // GET: /Admin/Raporlar?baslangic=2026-12-01&bitis=2026-12-31
    public async Task<IActionResult> Index(DateOnly? baslangic, DateOnly? bitis)
    {
        // Tarih seçilmediyse içinde bulunulan ayın raporu gösterilir (ayın ilk gününden son gününe).
        if (baslangic is null && bitis is null)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            baslangic = new DateOnly(bugun.Year, bugun.Month, 1);
            bitis = baslangic.Value.AddMonths(1).AddDays(-1);
        }

        var model = new AdminRaporViewModel { Baslangic = baslangic, Bitis = bitis };

        if (baslangic > bitis)
        {
            ModelState.AddModelError(nameof(AdminRaporViewModel.Bitis), "Bitiş tarihi, başlangıç tarihinden önce olamaz.");
            return View(model);
        }

        model.Satirlar = await _raporServisi.HizmetRaporuAsync(baslangic, bitis);
        return View(model);
    }
}
