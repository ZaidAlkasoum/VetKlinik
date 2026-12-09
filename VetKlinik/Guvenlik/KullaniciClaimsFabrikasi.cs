using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Guvenlik;

// Giriş yapan kullanıcının kimliğine "AdSoyad" bilgisini ekler; üst menüde e-posta yerine adı gösterilir.
public class KullaniciClaimsFabrikasi : UserClaimsPrincipalFactory<Kullanici, IdentityRole>
{
    public KullaniciClaimsFabrikasi(UserManager<Kullanici> userManager, RoleManager<IdentityRole> roleManager, IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Kullanici kullanici)
    {
        var kimlik = await base.GenerateClaimsAsync(kullanici);
        kimlik.AddClaim(new Claim("AdSoyad", kullanici.AdSoyad));
        return kimlik;
    }
}
