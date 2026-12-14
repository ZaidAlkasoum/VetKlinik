using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: randevular. Giriş gerekir; herkes sadece görmeye yetkili olduğu randevuları görür.
[ApiController]
[Route("api/randevular")]
[Produces("application/json")]
[Tags("Randevular")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevuServisi;

    public RandevularApiController(AppDbContext db, RandevuService randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    /// <summary>Randevuları listeler: üye kendi hayvanlarının, veteriner kendi randevularını, admin tüm randevuları görür.</summary>
    /// <param name="durum">İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<RandevuDto>>> Listele(string? durum)
    {
        var sorgu = GorebildigiRandevular();

        if (!string.IsNullOrWhiteSpace(durum))
        {
            // Enum.TryParse "5" gibi sayıları da kabul eder; IsDefined ile sadece tanımlı durumlara izin verilir.
            if (!Enum.TryParse<RandevuDurumu>(durum, ignoreCase: true, out var secilenDurum) || !Enum.IsDefined(secilenDurum))
                return BadRequest(new HataDto("Geçersiz durum. Geçerli değerler: " + string.Join(", ", Enum.GetNames<RandevuDurumu>()) + "."));

            sorgu = sorgu.Where(r => r.Durum == secilenDurum);
        }

        return await DtoyaCevir(sorgu.OrderByDescending(r => r.Baslangic)).ToListAsync();
    }

    /// <summary>Tek bir randevuyu getirir (sadece görmeye yetkili olunan randevular).</summary>
    /// <param name="id">Randevu numarası</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await DtoyaCevir(GorebildigiRandevular().Where(r => r.Id == id)).FirstOrDefaultAsync();
        if (randevu is null)
            return NotFound(new HataDto("Randevu bulunamadı."));

        return randevu;
    }

    /// <summary>Üyenin kendi evcil hayvanı için yeni randevu talebi oluşturur. Randevu "Bekliyor" durumunda başlar.</summary>
    /// <param name="istek">Hayvan, hizmet, hekim, başlangıç zamanı ve isteğe bağlı not</param>
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Boş not kaydedilmez. Baslangic [Required] olduğu için buraya geldiğinde değeri vardır (.Value).
        var sahipNotu = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim();
        var talep = new RandevuTalebi(istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic!.Value, sahipNotu);

        // Tüm kurallar (hayvan bu üyenin mi, çalışma saatleri, hekim müsaitliği, çakışma) serviste kontrol edilir.
        var sonuc = await _randevuServisi.RandevuOlusturAsync(talep, User.KullaniciId());
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Mesaj));

        var randevuId = sonuc.Randevu!.Id;
        var randevu = await DtoyaCevir(_db.Randevular.Where(r => r.Id == randevuId)).FirstAsync();

        // 201 Created + Location başlığı (yeni randevunun adresi: api/randevular/{id})
        return CreatedAtAction(nameof(Getir), new { id = randevuId }, randevu);
    }

    // Giriş yapan kullanıcının görmeye yetkili olduğu randevular.
    private IQueryable<Randevu> GorebildigiRandevular()
    {
        var kullaniciId = User.KullaniciId();

        if (User.AdminMi())
            return _db.Randevular;

        if (User.VeterinerMi())
            return _db.Randevular.Where(r => r.Veteriner!.KullaniciId == kullaniciId);

        return _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    // Entity -> DTO dönüşümü. Hayvan, hizmet ve hekim adları aynı sorguda (JOIN ile) okunur.
    private static IQueryable<RandevuDto> DtoyaCevir(IQueryable<Randevu> sorgu) =>
        sorgu.Select(r => new RandevuDto(
            r.Id,
            r.EvcilHayvanId,
            r.EvcilHayvan!.Ad,
            r.HizmetId,
            r.Hizmet!.Ad,
            r.VeterinerId,
            r.Veteriner!.AdSoyad,
            r.Baslangic,
            r.Bitis,
            r.SureDakika,
            r.Ucret,
            r.Durum.ToString(),
            r.Durum.GorunenAd(),
            r.SahipNotu,
            r.RetNedeni,
            r.MuayeneNotu));
}
