using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// MCP istemcilerinin (Claude Desktop, MCP Inspector vb.) kullanacağı kişisel erişim anahtarlarını yönetir.
// Anahtar sadece bir kez gösterilir; veritabanında yalnızca SHA-256 özeti tutulur.
public class McpAnahtarService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public McpAnahtarService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    public async Task<string> YeniAnahtarOlusturAsync(string kullaniciId)
    {
        var kullanici = await _db.Users.FirstAsync(k => k.Id == kullaniciId);

        // 24 baytlık rastgele değer -> 48 karakterlik hex. Başındaki "vk_" anahtarın bu uygulamaya ait olduğunu belli eder.
        var anahtar = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        kullanici.McpAnahtarOzeti = OzetAl(anahtar); // eski anahtar varsa geçersiz olur
        kullanici.McpAnahtarTarihi = _zaman.GetLocalNow().DateTime;
        await _db.SaveChangesAsync();
        return anahtar;
    }

    public async Task AnahtariSilAsync(string kullaniciId)
    {
        var kullanici = await _db.Users.FirstAsync(k => k.Id == kullaniciId);
        kullanici.McpAnahtarOzeti = null;
        kullanici.McpAnahtarTarihi = null;
        await _db.SaveChangesAsync();
    }

    public async Task<Kullanici?> AnahtarSahibiniBulAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar))
            return null;

        var ozet = OzetAl(anahtar.Trim());
        return await _db.Users.FirstOrDefaultAsync(k => k.McpAnahtarOzeti == ozet);
    }

    private static string OzetAl(string metin) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));
}
