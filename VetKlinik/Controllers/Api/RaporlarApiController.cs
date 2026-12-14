using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: yönetici raporları. Sadece Admin rolü erişebilir (diğer kullanıcılara 403 döner).
[ApiController]
[Route("api/raporlar")]
[Produces("application/json")]
[Tags("Raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly RaporService _raporServisi;

    public RaporlarApiController(RaporService raporServisi)
    {
        _raporServisi = raporServisi;
    }

    /// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu. Ciro sadece tamamlanan randevulardan hesaplanır.</summary>
    /// <param name="baslangic">Başlangıç tarihi (yyyy-MM-dd), boş bırakılabilir</param>
    /// <param name="bitis">Bitiş tarihi (yyyy-MM-dd, bu gün dahil), boş bırakılabilir</param>
    [HttpGet("hizmetler")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value > bitis.Value)
            return BadRequest(new HataDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));

        // Gruplama (GroupBy) ve toplamlar RaporService içinde, veritabanında hesaplanır.
        var satirlar = await _raporServisi.HizmetRaporuAsync(baslangic, bitis);

        return satirlar
            .Select(s => new HizmetRaporDto(s.HizmetId, s.HizmetAdi, s.RandevuSayisi, s.TamamlananSayisi, s.Ciro))
            .ToList();
    }
}
