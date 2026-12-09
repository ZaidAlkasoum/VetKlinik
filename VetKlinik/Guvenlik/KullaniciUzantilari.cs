using System.Security.Claims;
using VetKlinik.Models;

namespace VetKlinik.Guvenlik;

public static class KullaniciUzantilari
{
    // Giriş yapmış kullanıcının Id'si (AspNetUsers.Id). Tüm "sadece kendi verisi" kontrolleri bununla yapılır.
    public static string KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public static bool AdminMi(this ClaimsPrincipal kullanici) => kullanici.IsInRole(Roller.Admin);

    public static bool VeterinerMi(this ClaimsPrincipal kullanici) => kullanici.IsInRole(Roller.Veteriner);

    // Admin ve veterinerler tüm hayvanları görebilir; üye sadece kendi hayvanını görebilir.
    public static bool HayvaniGorebilir(this ClaimsPrincipal kullanici, EvcilHayvan hayvan) =>
        kullanici.AdminMi() || kullanici.VeterinerMi() || hayvan.SahipId == kullanici.KullaniciId();
}
