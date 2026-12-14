using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// REST API: kliniğin sunduğu hizmetler. Herkese açıktır (giriş gerekmez).
[ApiController]
[Route("api/hizmetler")]
[Produces("application/json")]
[Tags("Hizmetler")]
[AllowAnonymous]
public class HizmetlerApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public HizmetlerApiController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Kliniğin hizmetlerini listeler.</summary>
    /// <param name="aktif">true: sadece aktif hizmetler, false: sadece pasif hizmetler, boş: hepsi.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HizmetDto>>> Listele(bool? aktif)
    {
        var sorgu = _db.Hizmetler.AsQueryable();

        // LINQ filtresi: parametre gönderildiyse sorguya Where eklenir (SQL'de WHERE koşulu olur).
        if (aktif.HasValue)
            sorgu = sorgu.Where(h => h.Aktif == aktif.Value);

        return await DtoyaCevir(sorgu.OrderBy(h => h.Ad)).ToListAsync();
    }

    /// <summary>Tek bir hizmetin bilgilerini getirir.</summary>
    /// <param name="id">Hizmet numarası</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await DtoyaCevir(_db.Hizmetler.Where(h => h.Id == id)).FirstOrDefaultAsync();
        if (hizmet is null)
            return NotFound(new HataDto("Hizmet bulunamadı."));

        return hizmet;
    }

    // Entity -> DTO dönüşümü LINQ Select ile yapılır; veritabanından sadece bu sütunlar okunur.
    // Liste ve tek kayıt action'ları aynı dönüşümü kullandığı için ayrı bir metoda alındı.
    private static IQueryable<HizmetDto> DtoyaCevir(IQueryable<Hizmet> sorgu) =>
        sorgu.Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Aktif));
}
