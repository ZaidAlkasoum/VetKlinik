using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Guvenlik;

// "Authorization: Bearer vk_..." başlığıyla gelen istekleri doğrular.
// MCP istemcileri ve REST API çağrıları tarayıcı çerezi kullanamadığı için bu yöntem gerekir.
public class AnahtarDogrulama : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "Anahtar";

    private readonly McpAnahtarService _anahtarServisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public AnahtarDogrulama(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        McpAnahtarService anahtarServisi,
        SignInManager<Kullanici> girisYoneticisi)
        : base(options, logger, encoder)
    {
        _anahtarServisi = anahtarServisi;
        _girisYoneticisi = girisYoneticisi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        var kullanici = await _anahtarServisi.AnahtarSahibiniBulAsync(anahtar);
        if (kullanici is null)
            return AuthenticateResult.Fail("Geçersiz erişim anahtarı.");

        // Kullanıcının Id, e-posta ve rol bilgilerini içeren kimliği oluşturur (çerezle girişteki kimlikle aynı).
        var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Scheme.Name));
    }
}
