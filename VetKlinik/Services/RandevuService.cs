using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Bir hekimin belirli bir günde boş olan randevu saatleri.
public record UygunHekim(int VeterinerId, string VeterinerAdi, string? Unvan, List<DateTime> Saatler);

// Yeni randevu için gerekli bilgiler (MVC formu, REST API ve MCP aracı aynı talebi kullanır).
public record RandevuTalebi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? SahipNotu);

public record IslemSonucu(bool Basarili, string Mesaj)
{
    public static IslemSonucu Tamam(string mesaj) => new(true, mesaj);
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}

public record RandevuSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null);

// RANDEVU İŞ KURALLARI BURADA TOPLANIR.
// MVC controller'ları, REST API ve MCP araçları bu sınıfı kullanır; böylece kurallar tek bir yerde yazılmış olur.
public class RandevuService
{
    // Boş saatler 15 dakikalık adımlarla listelenir (09:00, 09:15, 09:30 ...).
    public const int SlotAraligiDakika = 15;

    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public RandevuService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    // Seçilen hizmet ve gün için, hizmeti verebilen hekimlerin boş saatlerini hesaplar.
    // Boş saat = hekimin müsaitlik aralığı ∩ kliniğin çalışma saati − hekimin mevcut randevuları (hizmet süresi dahil)
    public async Task<List<UygunHekim>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var sonuc = new List<UygunHekim>();

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null || !hizmet.Aktif)
            return sonuc;

        var gun = tarih.DayOfWeek;
        var klinik = await _db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == gun);
        if (klinik is null || !klinik.Acik)
            return sonuc;

        // Bu hizmeti verebilen aktif hekimler ve sadece o günün müsaitlikleri
        var hekimler = await _db.Veterinerler
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // O gün bu hekimlerin dolu olduğu zaman aralıkları
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var hekimIdleri = hekimler.Select(h => h.Id).ToList();
        var doluAraliklar = await _db.Randevular
            .AktifOlanlar()
            .Where(r => hekimIdleri.Contains(r.VeterinerId) && r.Baslangic < gunSonu && r.Bitis > gunBasi)
            .Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis })
            .ToListAsync();

        var simdi = Simdi;
        foreach (var hekim in hekimler)
        {
            var saatler = new List<DateTime>();
            foreach (var musaitlik in hekim.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                // Hekimin müsaitliği ile kliniğin çalışma saatlerinin kesişimi
                var aralikBasi = tarih.ToDateTime(musaitlik.Baslangic > klinik.Acilis ? musaitlik.Baslangic : klinik.Acilis);
                var aralikSonu = tarih.ToDateTime(musaitlik.Bitis < klinik.Kapanis ? musaitlik.Bitis : klinik.Kapanis);

                for (var baslangic = aralikBasi; baslangic.AddMinutes(hizmet.SureDakika) <= aralikSonu; baslangic = baslangic.AddMinutes(SlotAraligiDakika))
                {
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                    if (baslangic <= simdi)
                        continue;

                    // İki aralık çakışır: (yeniBaşlangıç < mevcutBitiş) ve (mevcutBaşlangıç < yeniBitiş)
                    bool dolu = doluAraliklar.Any(r => r.VeterinerId == hekim.Id && baslangic < r.Bitis && r.Baslangic < bitis);
                    if (!dolu)
                        saatler.Add(baslangic);
                }
            }

            if (saatler.Count > 0)
                sonuc.Add(new UygunHekim(hekim.Id, hekim.AdSoyad, hekim.Unvan, saatler));
        }

        return sonuc;
    }

    // Belirli bir hekim/hizmet/saat için randevu alınıp alınamayacağını kontrol eder.
    // Uygunsa null döner; uygun değilse kullanıcıya gösterilecek nedeni döner.
    public async Task<string?> UygunlukHatasiAsync(int veterinerId, Hizmet hizmet, DateTime baslangic, int evcilHayvanId, int? haricRandevuId = null)
    {
        if (baslangic <= Simdi)
            return "Geçmiş bir tarih veya saat için randevu alınamaz.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return "Randevu aynı gün içinde bitmelidir.";

        var gun = baslangic.DayOfWeek;
        var basSaati = TimeOnly.FromDateTime(baslangic);
        var bitSaati = TimeOnly.FromDateTime(bitis);

        // 1) Klinik o gün ve saatte açık mı?
        var klinik = await _db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == gun);
        if (klinik is null || !klinik.Acik)
            return $"Klinik {Gunler.Ad(gun)} günleri kapalıdır.";
        if (basSaati < klinik.Acilis || bitSaati > klinik.Kapanis)
            return $"Klinik {Gunler.Ad(gun)} günleri {klinik.Acilis:HH:mm} - {klinik.Kapanis:HH:mm} arasında hizmet vermektedir. " +
                   $"Bu hizmet {hizmet.SureDakika} dakika sürdüğü için seçilen saat uygun değil.";

        // 2) Hekim bu hizmeti veriyor mu ve o saatte müsait mi?
        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim is null || !hekim.Aktif)
            return "Seçilen veteriner bulunamadı.";
        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return $"{hekim.AdSoyad} \"{hizmet.Ad}\" hizmetini vermemektedir.";

        var oGunkuMusaitlikler = hekim.Musaitlikler.Where(m => m.Gun == gun).OrderBy(m => m.Baslangic).ToList();
        if (!oGunkuMusaitlikler.Any(m => m.Baslangic <= basSaati && bitSaati <= m.Bitis))
        {
            var araliklar = oGunkuMusaitlikler.Count == 0
                ? "bu gün çalışmıyor"
                : "müsait olduğu saatler: " + string.Join(", ", oGunkuMusaitlikler.Select(m => $"{m.Baslangic:HH:mm}-{m.Bitis:HH:mm}"));
            return $"{hekim.AdSoyad} seçilen saatte müsait değil ({Gunler.Ad(gun)} {araliklar}). " +
                   $"Hizmet süresi {hizmet.SureDakika} dakikadır.";
        }

        // 3) Hekimin başka bir randevusuyla çakışıyor mu? (hizmet süresi dahil)
        var hekimCakisma = await _db.Randevular
            .AktifOlanlar()
            .Where(r => r.VeterinerId == veterinerId && r.Id != haricRandevuId && r.Baslangic < bitis && baslangic < r.Bitis)
            .OrderBy(r => r.Baslangic)
            .FirstOrDefaultAsync();
        if (hekimCakisma is not null)
            return $"{hekim.AdSoyad} {hekimCakisma.Baslangic:dd.MM.yyyy HH:mm} - {hekimCakisma.Bitis:HH:mm} arasında başka bir randevuda. " +
                   $"Seçtiğiniz hizmet {hizmet.SureDakika} dakika sürdüğü için bu saat onunla çakışıyor.";

        // 4) Aynı hayvanın aynı saatte başka bir randevusu var mı?
        var hayvanCakisma = await _db.Randevular
            .AktifOlanlar()
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.Id != haricRandevuId && r.Baslangic < bitis && baslangic < r.Bitis);
        if (hayvanCakisma)
            return "Bu evcil hayvanın aynı saatlerde başka bir randevusu var.";

        return null;
    }

    // Yeni randevu oluşturur. Randevu her zaman "Bekliyor" durumunda başlar.
    // yonetici = false ise hayvanın, işlemi yapan kullanıcıya ait olması zorunludur.
    public async Task<RandevuSonucu> RandevuOlusturAsync(RandevuTalebi talep, string kullaniciId, bool yonetici = false)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(talep.EvcilHayvanId);
        if (hayvan is null || (!yonetici && hayvan.SahipId != kullaniciId))
            return new RandevuSonucu(false, "Evcil hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(talep.HizmetId);
        if (hizmet is null || !hizmet.Aktif)
            return new RandevuSonucu(false, "Hizmet bulunamadı.");

        var hata = await UygunlukHatasiAsync(talep.VeterinerId, hizmet, talep.Baslangic, hayvan.Id);
        if (hata is not null)
            return new RandevuSonucu(false, hata);

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = talep.VeterinerId,
            Baslangic = talep.Baslangic,
            Bitis = talep.Baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = talep.SahipNotu,
            OlusturmaTarihi = Simdi
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return new RandevuSonucu(true, "Randevu talebiniz alındı. Hekim veya yönetici onayladığında kesinleşecek.", randevu);
    }

    // Admin'in randevuyu düzenlemesi. Saat, hekim veya hizmet değiştiyse uygunluk yeniden kontrol edilir.
    public async Task<IslemSonucu> RandevuGuncelleAsync(int randevuId, RandevuTalebi talep, RandevuDurumu durum, string? muayeneNotu, string? retNedeni)
    {
        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu is null)
            return IslemSonucu.Hata("Randevu bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(talep.HizmetId);
        if (hizmet is null)
            return IslemSonucu.Hata("Hizmet bulunamadı.");

        bool zamanDegisti = randevu.Baslangic != talep.Baslangic || randevu.VeterinerId != talep.VeterinerId
                            || randevu.HizmetId != talep.HizmetId || randevu.EvcilHayvanId != talep.EvcilHayvanId;
        bool aktifKalacak = durum != RandevuDurumu.Reddedildi && durum != RandevuDurumu.IptalEdildi;

        if (zamanDegisti && aktifKalacak)
        {
            var hata = await UygunlukHatasiAsync(talep.VeterinerId, hizmet, talep.Baslangic, talep.EvcilHayvanId, randevu.Id);
            if (hata is not null)
                return IslemSonucu.Hata(hata);
        }

        if (randevu.HizmetId != hizmet.Id)
        {
            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;
        }

        randevu.EvcilHayvanId = talep.EvcilHayvanId;
        randevu.HizmetId = hizmet.Id;
        randevu.VeterinerId = talep.VeterinerId;
        randevu.Baslangic = talep.Baslangic;
        randevu.Bitis = talep.Baslangic.AddMinutes(randevu.SureDakika);
        randevu.SahipNotu = talep.SahipNotu;
        randevu.Durum = durum;
        randevu.MuayeneNotu = muayeneNotu;
        randevu.RetNedeni = retNedeni;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu güncellendi.");
    }

    // Onay/ret/tamamlama işlemlerini sadece Admin veya randevunun kendi hekimi yapabilir.
    private async Task<Randevu?> YetkiliOlunanRandevuyuGetirAsync(int randevuId, string kullaniciId, bool yonetici)
    {
        return await _db.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId && (yonetici || r.Veteriner!.KullaniciId == kullaniciId));
    }

    public async Task<IslemSonucu> OnaylaAsync(int randevuId, string kullaniciId, bool yonetici)
    {
        var randevu = await YetkiliOlunanRandevuyuGetirAsync(randevuId, kullaniciId, yonetici);
        if (randevu is null)
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Hata("Sadece bekleyen randevular onaylanabilir.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RetNedeni = null;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu onaylandı.");
    }

    public async Task<IslemSonucu> ReddetAsync(int randevuId, string kullaniciId, bool yonetici, string? neden)
    {
        if (neden?.Length > 500)
            return IslemSonucu.Hata("Ret nedeni en fazla 500 karakter olabilir.");

        var randevu = await YetkiliOlunanRandevuyuGetirAsync(randevuId, kullaniciId, yonetici);
        if (randevu is null)
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            return IslemSonucu.Hata("Sadece bekleyen veya onaylanmış randevular reddedilebilir.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RetNedeni = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu reddedildi.");
    }

    // Hekim randevuyu tamamlar ve muayene notu girer (tamamlanmış randevunun notu sonradan düzenlenebilir).
    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool yonetici, string muayeneNotu)
    {
        if (string.IsNullOrWhiteSpace(muayeneNotu))
            return IslemSonucu.Hata("Muayene notu boş olamaz.");
        if (muayeneNotu.Length > 2000)
            return IslemSonucu.Hata("Muayene notu en fazla 2000 karakter olabilir.");

        var randevu = await YetkiliOlunanRandevuyuGetirAsync(randevuId, kullaniciId, yonetici);
        if (randevu is null)
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Hata("Sadece onaylanmış randevular tamamlanabilir.");
        if (randevu.Baslangic.Date > Simdi.Date)
            return IslemSonucu.Hata("İleri tarihli bir randevu henüz tamamlanamaz.");

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = muayeneNotu.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Muayene notu kaydedildi, randevu tamamlandı.");
    }

    // Üye kendi randevusunu, randevu saatinden önce iptal edebilir.
    public async Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            return IslemSonucu.Hata("Bu randevu iptal edilemez.");
        if (randevu.Baslangic <= Simdi)
            return IslemSonucu.Hata("Saati geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevunuz iptal edildi.");
    }
}
