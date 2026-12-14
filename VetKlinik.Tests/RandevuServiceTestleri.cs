using VetKlinik.Models;
using VetKlinik.Services;
using static VetKlinik.Tests.TestVeritabani;

namespace VetKlinik.Tests;

public class RandevuServiceTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private readonly RandevuService _servis;

    public RandevuServiceTestleri()
    {
        _servis = new RandevuService(_vt.Db, _vt.Zaman);
    }

    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task UygunSaatler_HekiminMusaitlikAraligindakiSaatleriListeler()
    {
        var sonuc = await _servis.UygunSaatleriGetirAsync(_vt.Muayene.Id, Pazartesi);

        var hekimA = Assert.Single(sonuc, h => h.VeterinerId == _vt.HekimA.Id);
        Assert.Equal(Saat(9, 0), hekimA.Saatler.First());
        Assert.Equal(Saat(11, 30), hekimA.Saatler.Last()); // 11:30 + 30 dk = 12:00 (müsaitlik sonu)
        Assert.Equal(11, hekimA.Saatler.Count);            // 09:00'dan 11:30'a 15 dk aralıklarla

        var hekimB = Assert.Single(sonuc, h => h.VeterinerId == _vt.HekimB.Id);
        Assert.Equal(Saat(13, 0), hekimB.Saatler.First());
        Assert.Equal(Saat(16, 30), hekimB.Saatler.Last());
    }

    [Fact]
    public async Task UygunSaatler_MevcutRandevuyuHizmetSuresiyleBirlikteDislar()
    {
        _vt.RandevuEkle(_vt.HekimA, _vt.Muayene, _vt.Pamuk, Saat(10, 0)); // 10:00-10:30 dolu

        var saatler = (await _servis.UygunSaatleriGetirAsync(_vt.Muayene.Id, Pazartesi, _vt.HekimA.Id)).Single().Saatler;

        Assert.Contains(Saat(9, 30), saatler);       // 09:30-10:00 -> çakışmaz
        Assert.DoesNotContain(Saat(9, 45), saatler); // 09:45-10:15 -> çakışır
        Assert.DoesNotContain(Saat(10, 0), saatler);
        Assert.DoesNotContain(Saat(10, 15), saatler);
        Assert.Contains(Saat(10, 30), saatler);      // 10:30-11:00 -> çakışmaz
    }

    [Fact]
    public async Task UygunSaatler_UzunHizmetIcinSadeceSigacakSaatleriGosterir()
    {
        var saatler = (await _servis.UygunSaatleriGetirAsync(_vt.Kisirlastirma.Id, Pazartesi)).Single().Saatler;

        Assert.Equal(Saat(9, 0), saatler.First());
        Assert.Equal(Saat(10, 0), saatler.Last()); // 10:00 + 120 dk = 12:00
    }

    [Fact]
    public async Task UygunSaatler_ReddedilenRandevuSaatiBosKalir()
    {
        _vt.RandevuEkle(_vt.HekimA, _vt.Muayene, _vt.Pamuk, Saat(10, 0), RandevuDurumu.Reddedildi);

        var saatler = (await _servis.UygunSaatleriGetirAsync(_vt.Muayene.Id, Pazartesi, _vt.HekimA.Id)).Single().Saatler;

        Assert.Contains(Saat(10, 0), saatler);
    }

    [Fact]
    public async Task UygunSaatler_KlinikKapaliGundeBosListeDoner()
    {
        var pazar = Pazartesi.AddDays(6);

        var sonuc = await _servis.UygunSaatleriGetirAsync(_vt.Muayene.Id, pazar);

        Assert.Empty(sonuc);
    }

    [Fact]
    public async Task RandevuOlustur_GecerliTalepBekliyorDurumundaKaydedilir()
    {
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Muayene.Id, _vt.HekimA.Id, Saat(9, 30), "Kontrol");

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.Equal(RandevuDurumu.Bekliyor, sonuc.Randevu!.Durum);
        Assert.Equal(Saat(10, 0), sonuc.Randevu.Bitis);
        Assert.Equal(600, sonuc.Randevu.Ucret);
    }

    [Fact]
    public async Task RandevuOlustur_HizmetSuresiBoyuncaCakismaVarsaNedeniniAciklar()
    {
        _vt.RandevuEkle(_vt.HekimA, _vt.Kisirlastirma, _vt.Boncuk, Saat(10, 0)); // 10:00-12:00 dolu
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Muayene.Id, _vt.HekimA.Id, Saat(9, 45), null); // 09:45-10:15

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.False(sonuc.Basarili);
        Assert.Contains("çakışıyor", sonuc.Mesaj);
    }

    [Fact]
    public async Task RandevuOlustur_HizmetMusaitlikBitiminiAsarsaReddeder()
    {
        // Kısırlaştırma 120 dk: 11:00'de başlarsa 13:00'te biter ama hekim 12:00'ye kadar müsait
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Kisirlastirma.Id, _vt.HekimA.Id, Saat(11, 0), null);

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.False(sonuc.Basarili);
        Assert.Contains("müsait değil", sonuc.Mesaj);
    }

    [Fact]
    public async Task RandevuOlustur_HekiminVermedigiHizmetiReddeder()
    {
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Kisirlastirma.Id, _vt.HekimB.Id, Saat(13, 0), null);

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.False(sonuc.Basarili);
        Assert.Contains("vermemektedir", sonuc.Mesaj);
    }

    [Fact]
    public async Task RandevuOlustur_BaskasininHayvaniIcinRandevuAlinamaz()
    {
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Muayene.Id, _vt.HekimA.Id, Saat(9, 0), null);

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip2.Id); // Pamuk, Sahip1'in hayvanı

        Assert.False(sonuc.Basarili);
        Assert.Equal("Evcil hayvan bulunamadı.", sonuc.Mesaj);
    }

    [Fact]
    public async Task RandevuOlustur_GecmisSaatReddedilir()
    {
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Muayene.Id, _vt.HekimA.Id, Simdi.AddHours(-1), null);

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.False(sonuc.Basarili);
        Assert.Contains("Geçmiş", sonuc.Mesaj);
    }

    [Fact]
    public async Task RandevuOlustur_AyniHayvaninCakisanRandevusuOlamaz()
    {
        // Pamuk'un 13:00-13:30 arasında hekim B ile randevusu var.
        _vt.RandevuEkle(_vt.HekimB, _vt.Muayene, _vt.Pamuk, Saat(13, 0));
        // Hekim A'yı da 13:00-14:00 arası müsait yapıp Pamuk'u 13:15'te hekim A'ya almaya çalışıyoruz.
        _vt.HekimA.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new(13, 0), Bitis = new(14, 0) });
        await _vt.Db.SaveChangesAsync();
        var talep = new RandevuTalebi(_vt.Pamuk.Id, _vt.Muayene.Id, _vt.HekimA.Id, Saat(13, 15), null);

        var sonuc = await _servis.RandevuOlusturAsync(talep, _vt.Sahip1.Id);

        Assert.False(sonuc.Basarili);
        Assert.Contains("evcil hayvanın", sonuc.Mesaj);
    }

    [Fact]
    public async Task Onayla_SadeceRandevununKendiHekimiOnaylayabilir()
    {
        var randevu = _vt.RandevuEkle(_vt.HekimA, _vt.Muayene, _vt.Pamuk, Saat(10, 0));

        var baskaHekim = await _servis.OnaylaAsync(randevu.Id, _vt.HekimB.KullaniciId, yonetici: false);
        var kendiHekimi = await _servis.OnaylaAsync(randevu.Id, _vt.HekimA.KullaniciId, yonetici: false);

        Assert.False(baskaHekim.Basarili);
        Assert.True(kendiHekimi.Basarili);
        Assert.Equal(RandevuDurumu.Onaylandi, randevu.Durum);
    }

    [Fact]
    public async Task IptalEt_UyeBaskasininRandevusunuIptalEdemez()
    {
        var randevu = _vt.RandevuEkle(_vt.HekimA, _vt.Muayene, _vt.Pamuk, Saat(10, 0));

        var sonuc = await _servis.IptalEtAsync(randevu.Id, _vt.Sahip2.Id);

        Assert.False(sonuc.Basarili);
        Assert.Equal(RandevuDurumu.Bekliyor, randevu.Durum);
    }
}
