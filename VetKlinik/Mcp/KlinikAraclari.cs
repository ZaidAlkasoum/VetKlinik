using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Yapay zekâ asistanlarının (Claude, MCP Inspector vb.) çağırabileceği MCP araçları.
// Program.cs'teki WithToolsFromAssembly(), [McpServerToolType] ile işaretli bu sınıfı otomatik bulur.
// Her araç çağrısında sınıfın yeni bir nesnesi oluşturulur; servisler constructor üzerinden (DI) gelir.
// Araçlar iş kurallarını tekrar yazmaz: MVC sayfaları ve REST API'nin kullandığı RandevuService ve AsiService'i çağırır.
// Kullanıcıya ait veri döndüren her araç sadece aracı çağıran üyenin verisini kullanır.
[McpServerToolType]
public class KlinikAraclari
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevuServisi;
    private readonly AsiService _asiServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikAraclari(AppDbContext db, RandevuService randevuServisi, AsiService asiServisi, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "hizmetleri_listele", Title = "Hizmetleri listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu aktif hizmetleri listeler: id, ad, sureDakika (süre, dakika), ucret (TL). " +
                 "uygun_saatler ve randevu_olustur araçlarına verilecek hizmetId değerini bulmak için kullanın.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
            .ToListAsync();

        return JsonaCevir(hizmetler);
    }

    [McpServerTool(Name = "evcil_hayvanlarim", Title = "Evcil hayvanlarım", ReadOnly = true)]
    [Description("Giriş yapan üyenin kayıtlı evcil hayvanlarını listeler: id, ad, tur, irk, dogumTarihi (yyyy-MM-dd), kilo (kg). " +
                 "Diğer araçlar hayvanı adıyla (ad) ister.")]
    public async Task<string> EvcilHayvanlarim()
    {
        var kullaniciId = GirisYapanUyeId();

        var hayvanlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo })
            .ToListAsync();

        return JsonaCevir(hayvanlar);
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun randevu saatleri", ReadOnly = true)]
    [Description("Belirli bir tarihte, seçilen hizmet için müsait veteriner hekimleri ve boş başlangıç saatlerini (HH:mm) listeler. " +
                 "Sonuç: [{ veterinerId, veterinerAdi, saatler: [\"09:00\", ...] }]. " +
                 "hizmetId için önce hizmetleri_listele aracını kullanın; dönen veterinerId ve saat randevu_olustur aracında kullanılır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele sonucundaki id)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-10")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            throw new McpException("Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-10.");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (gun < bugun)
            throw new McpException($"Geçmiş bir tarih için randevu alınamaz. Bugünün tarihi: {bugun:yyyy-MM-dd}.");

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
            throw new McpException($"{hizmetId} numaralı aktif bir hizmet bulunamadı. Hizmetleri görmek için hizmetleri_listele aracını kullanın.");

        // Boş saat hesabı servis katmanında yapılır (MVC randevu sayfası ve REST API de aynı metodu kullanır).
        var hekimler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (hekimler.Count == 0)
            return $"{gun:yyyy-MM-dd} ({Gunler.Ad(gun.DayOfWeek)}) tarihinde \"{hizmet.Ad}\" hizmeti için boş saat yok. " +
                   "Klinik o gün kapalı olabilir veya tüm saatler dolu olabilir; başka bir tarih deneyin.";

        var sonuc = hekimler.Select(h => new
        {
            h.VeterinerId,
            h.VeterinerAdi,
            Saatler = h.Saatler.Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList()
        });

        return JsonaCevir(sonuc);
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true)]
    [Description("Üyenin bir evcil hayvanının aşı geçmişini, yaklaşan ve geciken aşılarını getirir (tarihler yyyy-MM-dd). " +
                 "\"Pamuk'un bir sonraki aşısı ne zaman?\" gibi sorular için kullanın; 'ozet' alanı kısa cevabı içerir.")]
    public async Task<string> AsiTakvimiGetir(
        [Description("Evcil hayvanın adı. Örnek: Pamuk (büyük/küçük harf fark etmez)")] string hayvanAdi)
    {
        var kullaniciId = GirisYapanUyeId();
        var hayvan = await HayvaniBulAsync(kullaniciId, hayvanAdi);

        // Yaklaşan/geciken aşı hesabı servis katmanındadır (MVC sayfası ve REST API de aynı metodu kullanır).
        var takvim = await _asiServisi.TakvimGetirAsync(hayvan.Id);
        if (takvim is null)
            throw new McpException("Evcil hayvan bulunamadı.");

        return JsonaCevir(new
        {
            Hayvan = hayvan.Ad,
            Ozet = AsiOzeti(takvim),
            Gecmis = takvim.Gecmis.Select(AsiKaydiDto.Olustur),
            Yaklasan = takvim.Yaklasan.Select(AsiKaydiDto.Olustur),
            Geciken = takvim.Geciken.Select(AsiKaydiDto.Olustur)
        });
    }

    // VERİ YAZAN ARAÇ: veritabanına yeni randevu ekler.
    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", ReadOnly = false, Destructive = false)]
    [Description("Üyenin evcil hayvanı için yeni randevu talebi oluşturur (veritabanına yazar). " +
                 "Randevu \"Bekliyor\" durumunda oluşturulur; kesinleşmesi için klinik (hekim veya yönetici) onayı gerekir. " +
                 "Önce uygun_saatler aracıyla boş bir saat seçin. Saat uygun değilse veya başka bir randevuyla çakışıyorsa " +
                 "randevu oluşturulmaz: basarili=false döner ve mesaj alanı nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmet numarası (hizmetleri_listele sonucundaki id)")] int hizmetId,
        [Description("Veteriner numarası (uygun_saatler sonucundaki veterinerId)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-10 14:30")] string tarihSaat,
        [Description("Kliniğe iletilecek isteğe bağlı not (en fazla 500 karakter)")] string? not = null)
    {
        var kullaniciId = GirisYapanUyeId();

        if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            throw new McpException("Tarih ve saat yyyy-MM-dd HH:mm biçiminde olmalıdır. Örnek: 2026-12-10 14:30.");

        // Boş not kaydedilmez.
        var sahipNotu = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        if (sahipNotu != null && sahipNotu.Length > 500)
            throw new McpException("Not en fazla 500 karakter olabilir.");

        var hayvan = await HayvaniBulAsync(kullaniciId, hayvanAdi);

        // Tüm kurallar (çalışma saatleri, hekim müsaitliği, çakışma) serviste kontrol edilir; MVC ve REST API de aynı metodu kullanır.
        var talep = new RandevuTalebi(hayvan.Id, hizmetId, veterinerId, baslangic, sahipNotu);
        var sonuc = await _randevuServisi.RandevuOlusturAsync(talep, kullaniciId);
        if (!sonuc.Basarili)
            return JsonaCevir(new { Basarili = false, Mesaj = sonuc.Mesaj });

        // Hekim ve hizmet adlarını da göstermek için yeni randevu ilişkili tablolarla birlikte okunur.
        var randevuId = sonuc.Randevu!.Id;
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstAsync(r => r.Id == randevuId);

        return JsonaCevir(new { Basarili = true, Mesaj = sonuc.Mesaj, Randevu = RandevuBilgisi(randevu) });
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true)]
    [Description("Üyenin randevularını getirir: önce yaklaşan randevular (en yakından uzağa), sonra geçmişteki son 5 randevu. " +
                 "Tarihler yyyy-MM-dd HH:mm biçimindedir; durumlar Türkçedir (Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi).")]
    public async Task<string> Randevularim()
    {
        var kullaniciId = GirisYapanUyeId();
        var simdi = DateTime.Now;

        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .ToListAsync();

        var yaklasan = randevular
            .Where(r => r.Baslangic > simdi)
            .OrderBy(r => r.Baslangic)
            .Select(RandevuBilgisi);

        var gecmis = randevular
            .Where(r => r.Baslangic <= simdi)
            .OrderByDescending(r => r.Baslangic)
            .Take(5)
            .Select(RandevuBilgisi);

        return JsonaCevir(new { Yaklasan = yaklasan, Gecmis = gecmis });
    }

    // ---------- Yardımcı metotlar ----------

    // Aracı çağıran üyenin Id'si. Kimlik, isteğin "Authorization: Bearer vk_..." başlığından gelir (Guvenlik/AnahtarDogrulama).
    private string GirisYapanUyeId()
    {
        var kullaniciId = _httpContextAccessor.HttpContext?.User.KullaniciId();
        if (string.IsNullOrEmpty(kullaniciId))
            throw new McpException("Yetkisiz erişim.");

        return kullaniciId;
    }

    // Üyenin hayvanını adıyla bulur. Sadece bu üyenin hayvanları arasında arar; başkasının hayvanı asla bulunmaz.
    private async Task<EvcilHayvan> HayvaniBulAsync(string kullaniciId, string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            throw new McpException("Evcil hayvanın adını yazmalısınız.");

        var hayvan = await _asiServisi.SahibinHayvaniniBulAsync(kullaniciId, hayvanAdi);
        if (hayvan is not null)
            return hayvan;

        // Bulunamadıysa üyenin kendi hayvanlarının adlarını söyleyerek asistanın düzeltmesine yardım et.
        var adlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .Select(h => h.Ad)
            .ToListAsync();

        var kayitliHayvanlar = adlar.Count == 0
            ? "Kayıtlı evcil hayvanınız yok."
            : "Kayıtlı hayvanlarınız: " + string.Join(", ", adlar) + ".";
        throw new McpException($"\"{hayvanAdi}\" adında bir evcil hayvanınız bulunamadı. {kayitliHayvanlar}");
    }

    // Tek cümlelik cevap: "Pamuk için sıradaki aşı Kuduz, tarih: 2026-12-12 (10 gün sonra)."
    private static string AsiOzeti(AsiTakvimi takvim)
    {
        string ozet;
        if (takvim.Yaklasan.Count > 0)
        {
            var siradaki = takvim.Yaklasan[0]; // servis yaklaşan aşıları tarihe göre sıralı döndürür
            var tarih = siradaki.SonrakiDozTarihi!.Value;
            int kalanGun = tarih.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;
            var neZaman = kalanGun switch
            {
                0 => "bugün",
                1 => "yarın",
                _ => $"{kalanGun} gün sonra"
            };
            ozet = $"{takvim.Hayvan.Ad} için sıradaki aşı {siradaki.AsiAdi}, tarih: {tarih:yyyy-MM-dd} ({neZaman}).";
        }
        else
        {
            ozet = $"{takvim.Hayvan.Ad} için planlanmış yaklaşan bir aşı yok.";
        }

        if (takvim.Geciken.Count > 0)
            ozet += " Geciken aşılar: " + string.Join(", ", takvim.Geciken.Select(a => $"{a.AsiAdi} ({a.SonrakiDozTarihi:yyyy-MM-dd})")) + ".";

        return ozet;
    }

    // Randevuyu asistanın kolay okuyacağı sade bir nesneye çevirir (durum Türkçe adıyla yazılır).
    private static object RandevuBilgisi(Randevu r) => new
    {
        r.Id,
        Hayvan = r.EvcilHayvan?.Ad,
        Hizmet = r.Hizmet?.Ad,
        Hekim = r.Veteriner?.AdSoyad,
        Baslangic = r.Baslangic.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        Bitis = r.Bitis.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        r.Ucret,
        Durum = r.Durum.GorunenAd(),
        r.SahipNotu,
        r.RetNedeni,
        r.MuayeneNotu
    };

    // Araç sonuçları JSON metni olarak asistana gönderilir.
    // UnsafeRelaxedJsonEscaping: Türkçe harfler ve kesme işareti "ş" gibi kaçış kodlarına çevrilmez, okunur kalır.
    // ("Unsafe" uyarısı metnin HTML içine gömülmesiyle ilgilidir; burada sonuç bir web sayfasına yazılmıyor.)
    private static readonly JsonSerializerOptions JsonAyarlari = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, // boş (null) alanlar yazılmaz
        WriteIndented = true
    };

    private static string JsonaCevir(object deger) => JsonSerializer.Serialize(deger, JsonAyarlari);
}
