using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında veritabanını oluşturur (migration) ve başlangıç verilerini ekler.
public static class SeedData
{
    // Ödevde istenen admin hesabı
    public const string AdminEposta = "b241210561@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    // Deneme hesapları (README'de de yazılı)
    public const string VeterinerSifre = "vet123";
    public const string UyeSifre = "uye123";

    public static async Task BaslatAsync(IServiceProvider servisler)
    {
        using var kapsam = servisler.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<AppDbContext>();
        var kullanicilar = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var roller = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabı
        await KullaniciOlusturAsync(kullanicilar, AdminEposta, AdminSifre, "Klinik Yöneticisi", Roller.Admin);

        // 3) Örnek veriler sadece veritabanı boşken eklenir
        if (await db.Hizmetler.AnyAsync())
            return;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // Kliniğin çalışma saatleri: hafta içi 09-18, cumartesi 10-16, pazar kapalı
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            db.CalismaSaatleri.Add(gun switch
            {
                DayOfWeek.Sunday => new CalismaSaati { Gun = gun, Acik = false, Acilis = new(9, 0), Kapanis = new(18, 0) },
                DayOfWeek.Saturday => new CalismaSaati { Gun = gun, Acik = true, Acilis = new(10, 0), Kapanis = new(16, 0) },
                _ => new CalismaSaati { Gun = gun, Acik = true, Acilis = new(9, 0), Kapanis = new(18, 0) }
            });
        }

        // Hizmetler
        var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve muayene.", SureDakika = 30, Ucret = 600 };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz ve parazit aşıları.", SureDakika = 15, Ucret = 400 };
        var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Kedi ve köpekler için kısırlaştırma operasyonu.", SureDakika = 120, Ucret = 4500 };
        var dis = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Diş taşı temizliği ve ağız bakımı.", SureDakika = 60, Ucret = 1800 };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi, banyo ve tırnak bakımı.", SureDakika = 60, Ucret = 900 };
        var dermatoloji = new Hizmet { Ad = "Dermatoloji Muayenesi", Aciklama = "Deri ve tüy hastalıkları muayenesi.", SureDakika = 30, Ucret = 750 };
        var egzotik = new Hizmet { Ad = "Egzotik Hayvan Muayenesi", Aciklama = "Kuş, sürüngen ve kemirgen muayenesi.", SureDakika = 45, Ucret = 850 };
        db.Hizmetler.AddRange(muayene, asi, kisirlastirma, dis, tiras, dermatoloji, egzotik);

        // Uzmanlık alanları
        var kucukHayvan = new UzmanlikAlani { Ad = "Küçük Hayvan" };
        var egzotikHayvan = new UzmanlikAlani { Ad = "Egzotik Hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var deri = new UzmanlikAlani { Ad = "Dermatoloji" };
        var disSagligi = new UzmanlikAlani { Ad = "Diş Sağlığı" };
        db.UzmanlikAlanlari.AddRange(kucukHayvan, egzotikHayvan, cerrahi, deri, disSagligi);

        // Veteriner hekimler (her birinin "Veteriner" rolünde bir kullanıcı hesabı var)
        var ayse = new Veteriner
        {
            AdSoyad = "Ayşe Yılmaz", Unvan = "Uzm. Vet. Hekim", Telefon = "0264 111 22 33",
            Biyografi = "Küçük hayvan cerrahisi üzerine 10 yıllık deneyim.",
            KullaniciId = (await KullaniciOlusturAsync(kullanicilar, "ayse.yilmaz@vetklinik.com", VeterinerSifre, "Ayşe Yılmaz", Roller.Veteriner)).Id,
            UzmanlikAlanlari = { kucukHayvan, cerrahi },
            Hizmetler = { muayene, asi, kisirlastirma },
            Musaitlikler = HaftaIci(new(9, 0), new(12, 30)).Concat(HaftaIci(new(13, 30), new(17, 0))).ToList()
        };
        var mehmet = new Veteriner
        {
            AdSoyad = "Mehmet Demir", Unvan = "Vet. Hekim", Telefon = "0264 111 22 34",
            Biyografi = "Deri hastalıkları ve evcil hayvan bakımı.",
            KullaniciId = (await KullaniciOlusturAsync(kullanicilar, "mehmet.demir@vetklinik.com", VeterinerSifre, "Mehmet Demir", Roller.Veteriner)).Id,
            UzmanlikAlanlari = { deri, kucukHayvan },
            Hizmetler = { muayene, asi, dermatoloji, tiras },
            Musaitlikler =
            {
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new(10, 0), Bitis = new(18, 0) },
                new Musaitlik { Gun = DayOfWeek.Wednesday, Baslangic = new(10, 0), Bitis = new(18, 0) },
                new Musaitlik { Gun = DayOfWeek.Friday, Baslangic = new(10, 0), Bitis = new(18, 0) },
                new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new(10, 0), Bitis = new(16, 0) }
            }
        };
        var zeynep = new Veteriner
        {
            AdSoyad = "Zeynep Kaya", Unvan = "Vet. Hekim", Telefon = "0264 111 22 35",
            Biyografi = "Egzotik hayvanlar ve diş sağlığı.",
            KullaniciId = (await KullaniciOlusturAsync(kullanicilar, "zeynep.kaya@vetklinik.com", VeterinerSifre, "Zeynep Kaya", Roller.Veteriner)).Id,
            UzmanlikAlanlari = { egzotikHayvan, disSagligi },
            Hizmetler = { muayene, asi, dis, egzotik },
            Musaitlikler =
            {
                new Musaitlik { Gun = DayOfWeek.Tuesday, Baslangic = new(9, 0), Bitis = new(18, 0) },
                new Musaitlik { Gun = DayOfWeek.Thursday, Baslangic = new(9, 0), Bitis = new(18, 0) },
                new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new(10, 0), Bitis = new(14, 0) }
            }
        };
        db.Veterinerler.AddRange(ayse, mehmet, zeynep);

        // Üyeler ve evcil hayvanları
        var deniz = await KullaniciOlusturAsync(kullanicilar, "uye@vetklinik.com", UyeSifre, "Deniz Arslan", Roller.Uye);
        var can = await KullaniciOlusturAsync(kullanicilar, "uye2@vetklinik.com", UyeSifre, "Can Öztürk", Roller.Uye);

        var pamuk = new EvcilHayvan { Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", DogumTarihi = new(2022, 4, 12), Kilo = 4.2m, SahipId = deniz.Id };
        var karabas = new EvcilHayvan { Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", DogumTarihi = new(2019, 8, 3), Kilo = 46.5m, SahipId = deniz.Id };
        var limon = new EvcilHayvan { Ad = "Limon", Tur = "Kuş", Irk = "Muhabbet Kuşu", DogumTarihi = new(2024, 2, 20), Kilo = 0.04m, SahipId = can.Id };
        var boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Kedi", Irk = "British Shorthair", DogumTarihi = new(2023, 1, 15), Kilo = 5.1m, SahipId = can.Id };
        db.EvcilHayvanlar.AddRange(pamuk, karabas, limon, boncuk);

        // Aşı kayıtları (tarihler bugüne göre hesaplanır, böylece "yaklaşan" ve "geciken" aşılar hep görünür)
        db.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvan = pamuk, AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-11).AddDays(-20), SonrakiDozTarihi = bugun.AddDays(10), Veteriner = ayse },
            new AsiKaydi { EvcilHayvan = pamuk, AsiAdi = "Karma Aşı (FVRCP)", YapilmaTarihi = bugun.AddMonths(-2), SonrakiDozTarihi = bugun.AddMonths(10), Veteriner = ayse },
            new AsiKaydi { EvcilHayvan = pamuk, AsiAdi = "İç Parazit", YapilmaTarihi = bugun.AddMonths(-4), SonrakiDozTarihi = bugun.AddMonths(-1), Notlar = "Tablet olarak verildi." },
            new AsiKaydi { EvcilHayvan = karabas, AsiAdi = "Karma Aşı (DHPPi)", YapilmaTarihi = bugun.AddMonths(-13), SonrakiDozTarihi = bugun.AddMonths(-1), Veteriner = ayse },
            new AsiKaydi { EvcilHayvan = karabas, AsiAdi = "Karma Aşı (DHPPi)", YapilmaTarihi = bugun.AddDays(-30), SonrakiDozTarihi = bugun.AddMonths(11), Veteriner = ayse },
            new AsiKaydi { EvcilHayvan = karabas, AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6), Veteriner = mehmet },
            new AsiKaydi { EvcilHayvan = boncuk, AsiAdi = "Karma Aşı (FVRCP)", YapilmaTarihi = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9), Veteriner = mehmet });

        // Randevular: geçmiş (tamamlanmış/reddedilmiş), onay bekleyen ve onaylanmış örnekler
        db.Randevular.AddRange(
            RandevuOlustur(pamuk, muayene, ayse, bugun.AddDays(-20), new(10, 0), RandevuDurumu.Tamamlandi,
                muayeneNotu: "Genel durumu iyi, kilosu ideal aralıkta. Tüy ve deri sağlıklı."),
            RandevuOlustur(karabas, asi, ayse, bugun.AddDays(-30), new(11, 0), RandevuDurumu.Tamamlandi,
                muayeneNotu: "Karma aşı (DHPPi) yapıldı. Yan etki gözlenmedi."),
            RandevuOlustur(boncuk, tiras, mehmet, bugun.AddDays(-15), new(14, 0), RandevuDurumu.Tamamlandi,
                muayeneNotu: "Tüy kesimi ve tırnak bakımı yapıldı."),
            RandevuOlustur(limon, egzotik, zeynep, bugun.AddDays(-10), new(10, 0), RandevuDurumu.Reddedildi,
                retNedeni: "Hekim o gün kongrede, lütfen başka bir gün seçin."),
            RandevuOlustur(karabas, dermatoloji, mehmet, bugun.AddDays(-1), new(15, 0), RandevuDurumu.Onaylandi,
                sahipNotu: "Kulak arkasında kızarıklık var."),
            RandevuOlustur(pamuk, asi, ayse, SonrakiGun(bugun, HaftaIciGunleri), new(10, 0), RandevuDurumu.Bekliyor,
                sahipNotu: "Kuduz aşısının zamanı geldi."),
            RandevuOlustur(boncuk, muayene, mehmet, SonrakiGun(bugun, DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday), new(11, 0), RandevuDurumu.Onaylandi),
            RandevuOlustur(limon, egzotik, zeynep, SonrakiGun(bugun, DayOfWeek.Tuesday, DayOfWeek.Thursday), new(10, 0), RandevuDurumu.Bekliyor));

        await db.SaveChangesAsync();
    }

    private static readonly DayOfWeek[] HaftaIciGunleri =
        { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

    private static IEnumerable<Musaitlik> HaftaIci(TimeOnly baslangic, TimeOnly bitis) =>
        HaftaIciGunleri.Select(g => new Musaitlik { Gun = g, Baslangic = baslangic, Bitis = bitis });

    // Bugünden sonraki ilk uygun gün (örn. bir sonraki salı veya perşembe)
    private static DateOnly SonrakiGun(DateOnly bugun, params DayOfWeek[] gunler)
    {
        var tarih = bugun.AddDays(1);
        while (!gunler.Contains(tarih.DayOfWeek))
            tarih = tarih.AddDays(1);
        return tarih;
    }

    private static Randevu RandevuOlustur(EvcilHayvan hayvan, Hizmet hizmet, Veteriner hekim, DateOnly tarih, TimeOnly saat,
        RandevuDurumu durum, string? muayeneNotu = null, string? retNedeni = null, string? sahipNotu = null)
    {
        var baslangic = tarih.ToDateTime(saat);
        return new Randevu
        {
            EvcilHayvan = hayvan,
            Hizmet = hizmet,
            Veteriner = hekim,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = durum,
            MuayeneNotu = muayeneNotu,
            RetNedeni = retNedeni,
            SahipNotu = sahipNotu,
            OlusturmaTarihi = baslangic.AddDays(-3)
        };
    }

    private static async Task<Kullanici> KullaniciOlusturAsync(UserManager<Kullanici> kullanicilar, string eposta, string sifre, string adSoyad, string rol)
    {
        var kullanici = await kullanicilar.FindByEmailAsync(eposta);
        if (kullanici is not null)
            return kullanici;

        kullanici = new Kullanici { UserName = eposta, Email = eposta, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await kullanicilar.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException($"{eposta} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));

        await kullanicilar.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
