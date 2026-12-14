using VetKlinik.Models;
using VetKlinik.Services;
using static VetKlinik.Tests.TestVeritabani;

namespace VetKlinik.Tests;

public class AsiServiceTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private readonly AsiService _servis;

    public AsiServiceTestleri()
    {
        _servis = new AsiService(_vt.Db, _vt.Zaman);
    }

    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task Takvim_YaklasanVeGecikenAsilariAyirir()
    {
        _vt.Db.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvanId = _vt.Pamuk.Id, AsiAdi = "Kuduz", YapilmaTarihi = Pazartesi.AddMonths(-11), SonrakiDozTarihi = Pazartesi.AddDays(10) },
            new AsiKaydi { EvcilHayvanId = _vt.Pamuk.Id, AsiAdi = "İç Parazit", YapilmaTarihi = Pazartesi.AddMonths(-4), SonrakiDozTarihi = Pazartesi.AddMonths(-1) });
        await _vt.Db.SaveChangesAsync();

        var takvim = await _servis.TakvimGetirAsync(_vt.Pamuk.Id);

        Assert.Equal(2, takvim!.Gecmis.Count);
        Assert.Equal("Kuduz", Assert.Single(takvim.Yaklasan).AsiAdi);
        Assert.Equal("İç Parazit", Assert.Single(takvim.Geciken).AsiAdi);
    }

    [Fact]
    public async Task Takvim_YenilenenAsininEskiDozuGecikmisSayilmaz()
    {
        // Eski dozun sonraki tarihi geçmiş ama aşı 1 ay önce yenilenmiş
        _vt.Db.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvanId = _vt.Pamuk.Id, AsiAdi = "Karma", YapilmaTarihi = Pazartesi.AddMonths(-13), SonrakiDozTarihi = Pazartesi.AddMonths(-1) },
            new AsiKaydi { EvcilHayvanId = _vt.Pamuk.Id, AsiAdi = "Karma", YapilmaTarihi = Pazartesi.AddMonths(-1), SonrakiDozTarihi = Pazartesi.AddMonths(11) });
        await _vt.Db.SaveChangesAsync();

        var takvim = await _servis.TakvimGetirAsync(_vt.Pamuk.Id);

        Assert.Empty(takvim!.Geciken);
        Assert.Equal(Pazartesi.AddMonths(11), Assert.Single(takvim.Yaklasan).SonrakiDozTarihi);
    }

    [Fact]
    public async Task SahibinHayvaniniBul_BaskasininHayvaniniBulmaz()
    {
        var kendi = await _servis.SahibinHayvaniniBulAsync(_vt.Sahip1.Id, "pamuk");
        var baskasi = await _servis.SahibinHayvaniniBulAsync(_vt.Sahip2.Id, "Pamuk");

        Assert.NotNull(kendi);
        Assert.Null(baskasi);
    }
}
