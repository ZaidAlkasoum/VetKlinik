using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Guvenlik;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: evcil hayvanlar ve aşı takvimi. Giriş gerekir (çerez veya "Bearer vk_..." anahtarı).
[ApiController]
[Route("api/evcilhayvanlar")]
[Produces("application/json")]
[Tags("Evcil Hayvanlar")]
[Authorize]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AsiService _asiServisi;

    public EvcilHayvanlarApiController(AppDbContext db, AsiService asiServisi)
    {
        _db = db;
        _asiServisi = asiServisi;
    }

    /// <summary>Evcil hayvanları listeler. Üye sadece kendi hayvanlarını, admin ve veteriner tüm hayvanları görür.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();

        if (!User.AdminMi() && !User.VeterinerMi())
        {
            var kullaniciId = User.KullaniciId();
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        return await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Sahip!.AdSoyad))
            .ToListAsync();
    }

    /// <summary>Bir evcil hayvanın aşı geçmişini, yaklaşan ve geciken aşılarını getirir.</summary>
    /// <param name="id">Evcil hayvan numarası</param>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        // Yaklaşan/geciken aşı hesabı servis katmanındadır (MVC sayfası ve MCP aracı da aynı metodu kullanır).
        var takvim = await _asiServisi.TakvimGetirAsync(id);

        // Başkasının hayvanı için 403 yerine 404 döner; böylece hangi numaraların var olduğu denenerek öğrenilemez.
        if (takvim is null || !User.HayvaniGorebilir(takvim.Hayvan))
            return NotFound(new HataDto("Evcil hayvan bulunamadı."));

        return AsiTakvimiDto.Olustur(takvim);
    }
}
