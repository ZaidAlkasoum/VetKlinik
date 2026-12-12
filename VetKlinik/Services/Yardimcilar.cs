using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Gün adlarını Türkçe göstermek ve haftayı Pazartesi'den başlatmak için yardımcı metotlar.
public static class Gunler
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    public static readonly DayOfWeek[] HaftaSirasi =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Ad(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

    // Pazartesi = 0 ... Pazar = 6 (sıralama için)
    public static int Sira(DayOfWeek gun) => ((int)gun + 6) % 7;
}

public static class EnumUzantilari
{
    // [Display(Name = "...")] ile verilen Türkçe adı döndürür. Örn: RandevuDurumu.Onaylandi -> "Onaylandı"
    public static string GorunenAd(this Enum deger)
    {
        var uye = deger.GetType().GetMember(deger.ToString()).FirstOrDefault();
        return uye?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
    }
}

public static class RandevuSorgulari
{
    // Reddedilmiş veya iptal edilmiş randevular hekimin takvimini meşgul etmez.
    public static IQueryable<Randevu> AktifOlanlar(this IQueryable<Randevu> sorgu) =>
        sorgu.Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);
}
