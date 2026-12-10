using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Herkese açık ana sayfa: çalışma saatleri, hizmetler/ücretler ve hekimler.
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public HomeController(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Simdi = _zaman.GetLocalNow().DateTime,
            CalismaSaatleri = (await _db.CalismaSaatleri.ToListAsync())
                .OrderBy(c => Gunler.Sira(c.Gun))
                .ToList(),
            Hizmetler = await _db.Hizmetler
                .Where(h => h.Aktif)
                .OrderBy(h => h.Ad)
                .ToListAsync(),
            Veterinerler = await _db.Veterinerler
                .Where(v => v.Aktif)
                .Include(v => v.UzmanlikAlanlari)
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
