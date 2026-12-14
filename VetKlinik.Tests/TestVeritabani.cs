using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Tests;

// Testlerde "şu an"ı sabitlemek için: böylece testler hangi gün çalıştırılırsa çalıştırılsın aynı sonucu verir.
public class SabitZaman : TimeProvider
{
    private readonly DateTime _simdi;
    public SabitZaman(DateTime simdi) => _simdi = simdi;
    public override DateTimeOffset GetUtcNow() => new(_simdi, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

// Her test için bellekte (SQLite in-memory) boş bir veritabanı kurar ve küçük bir örnek veri ekler.
//  - Şu an: Pazartesi 07.12.2026 08:00
//  - Klinik: hafta içi 09:00-18:00, pazar kapalı
//  - Hekim A: pazartesi 09:00-12:00, Muayene (30 dk) + Kısırlaştırma (120 dk)
//  - Hekim B: pazartesi 13:00-17:00, sadece Muayene
public sealed class TestVeritabani : IDisposable
{
    public static readonly DateTime Simdi = new(2026, 12, 7, 8, 0, 0); // Pazartesi
    public static readonly DateOnly Pazartesi = new(2026, 12, 7);

    private readonly SqliteConnection _baglanti;
    public AppDbContext Db { get; }
    public TimeProvider Zaman { get; } = new SabitZaman(Simdi);

    public Hizmet Muayene { get; private set; } = null!;
    public Hizmet Kisirlastirma { get; private set; } = null!;
    public Veteriner HekimA { get; private set; } = null!;
    public Veteriner HekimB { get; private set; } = null!;
    public Kullanici Sahip1 { get; private set; } = null!;
    public Kullanici Sahip2 { get; private set; } = null!;
    public EvcilHayvan Pamuk { get; private set; } = null!;
    public EvcilHayvan Boncuk { get; private set; } = null!;

    public TestVeritabani()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_baglanti).Options);
        Db.Database.EnsureCreated();
        OrnekVeriEkle();
    }

    private void OrnekVeriEkle()
    {
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            bool acik = gun != DayOfWeek.Sunday;
            Db.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, Acik = acik, Acilis = new(9, 0), Kapanis = new(18, 0) });
        }

        Muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 600 };
        Kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4500 };

        var hekimAKullanici = new Kullanici { Id = "hekimA", UserName = "a@test", Email = "a@test", AdSoyad = "Hekim A" };
        var hekimBKullanici = new Kullanici { Id = "hekimB", UserName = "b@test", Email = "b@test", AdSoyad = "Hekim B" };
        Sahip1 = new Kullanici { Id = "sahip1", UserName = "s1@test", Email = "s1@test", AdSoyad = "Sahip 1" };
        Sahip2 = new Kullanici { Id = "sahip2", UserName = "s2@test", Email = "s2@test", AdSoyad = "Sahip 2" };
        Db.Users.AddRange(hekimAKullanici, hekimBKullanici, Sahip1, Sahip2);

        HekimA = new Veteriner
        {
            AdSoyad = "Hekim A", KullaniciId = hekimAKullanici.Id,
            Hizmetler = { Muayene, Kisirlastirma },
            Musaitlikler = { new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new(9, 0), Bitis = new(12, 0) } }
        };
        HekimB = new Veteriner
        {
            AdSoyad = "Hekim B", KullaniciId = hekimBKullanici.Id,
            Hizmetler = { Muayene },
            Musaitlikler = { new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new(13, 0), Bitis = new(17, 0) } }
        };
        Db.Veterinerler.AddRange(HekimA, HekimB);

        Pamuk = new EvcilHayvan { Ad = "Pamuk", Tur = "Kedi", DogumTarihi = new(2022, 1, 1), Kilo = 4, SahipId = Sahip1.Id };
        Boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Kedi", DogumTarihi = new(2023, 1, 1), Kilo = 5, SahipId = Sahip2.Id };
        Db.EvcilHayvanlar.AddRange(Pamuk, Boncuk);

        Db.SaveChanges();
    }

    // Belirli bir saate doğrudan (kural kontrolü yapmadan) randevu ekler.
    public Randevu RandevuEkle(Veteriner hekim, Hizmet hizmet, EvcilHayvan hayvan, DateTime baslangic, RandevuDurumu durum = RandevuDurumu.Bekliyor)
    {
        var randevu = new Randevu
        {
            VeterinerId = hekim.Id, HizmetId = hizmet.Id, EvcilHayvanId = hayvan.Id,
            Baslangic = baslangic, Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret, Durum = durum, OlusturmaTarihi = Simdi
        };
        Db.Randevular.Add(randevu);
        Db.SaveChanges();
        return randevu;
    }

    public static DateTime Saat(int saat, int dakika = 0) => Pazartesi.ToDateTime(new TimeOnly(saat, dakika));

    public void Dispose()
    {
        Db.Dispose();
        _baglanti.Dispose();
    }
}
