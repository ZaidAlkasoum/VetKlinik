using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: veteriner hekimler ve belirli bir gün için uygun hekim/saat sorgusu. Herkese açıktır.
[ApiController]
[Route("api/veterinerler")]
[Produces("application/json")]
[Tags("Veterinerler")]
[AllowAnonymous]
public class VeterinerlerApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevuServisi;

    public VeterinerlerApiController(AppDbContext db, RandevuService randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    /// <summary>Klinikteki tüm (aktif) veteriner hekimleri listeler; uzmanlık alanına ve hizmete göre filtrelenebilir.</summary>
    /// <param name="uzmanlik">Uzmanlık alanının adında geçen metin, örn. "cerrahi" (büyük/küçük harf fark etmez).</param>
    /// <param name="hizmetId">Verilirse sadece bu hizmeti verebilen hekimler listelenir.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId)
    {
        var sorgu = _db.Veterinerler.Where(v => v.Aktif);

        // İsteğe bağlı LINQ filtreleri: sadece gönderilen parametreler sorguya eklenir.
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.Ad.ToLower().Contains(aranan)));
        }

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        return await DtoyaCevir(sorgu.OrderBy(v => v.AdSoyad)).ToListAsync();
    }

    /// <summary>Tek bir veteriner hekimin bilgilerini getirir.</summary>
    /// <param name="id">Veteriner numarası</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await DtoyaCevir(_db.Veterinerler.Where(v => v.Id == id && v.Aktif)).FirstOrDefaultAsync();
        if (veteriner is null)
            return NotFound(new HataDto("Veteriner bulunamadı."));

        return veteriner;
    }

    /// <summary>Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş başlangıç saatlerini getirir.</summary>
    /// <param name="hizmetId">Hizmet numarası</param>
    /// <param name="tarih">Tarih, yyyy-MM-dd biçiminde (örn. 2026-12-10)</param>
    [HttpGet("uygun")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler(int hizmetId, string? tarih)
    {
        // Tarih metin olarak alınıp burada çevrilir; böylece hatalı tarihte de { "mesaj": "..." } biçiminde cevap döner.
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return BadRequest(new HataDto("Geçerli bir tarih giriniz (yyyy-MM-dd biçiminde, örn. 2026-12-10)."));

        if (gun < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih için randevu alınamaz."));

        bool hizmetVar = await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId && h.Aktif);
        if (!hizmetVar)
            return NotFound(new HataDto("Hizmet bulunamadı."));

        // Boş saat hesabı servis katmanındadır; MVC randevu sayfası ve MCP aracı da aynı metodu kullanır.
        var hekimler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);

        return hekimler
            .Select(h => new UygunHekimDto(h.VeterinerId, h.VeterinerAdi, h.Unvan, h.Saatler))
            .ToList();
    }

    // Entity -> DTO dönüşümü. Uzmanlık ve hizmet listeleri de aynı sorguda sadece adlarıyla okunur.
    private static IQueryable<VeterinerDto> DtoyaCevir(IQueryable<Veteriner> sorgu) =>
        sorgu.Select(v => new VeterinerDto(
            v.Id,
            v.AdSoyad,
            v.Unvan,
            v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
            v.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => h.Ad).ToList()));
}
