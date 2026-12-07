using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// ASP.NET Core Identity'nin kullanıcı sınıfını genişletiyoruz.
// Admin, veteriner ve üye (hayvan sahibi) hesaplarının hepsi bu tabloda tutulur; farkı rolleri belirler.
public class Kullanici : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // MCP istemcisinin (Claude Desktop, MCP Inspector vb.) gönderdiği kişisel erişim anahtarının SHA-256 özeti.
    // Anahtarın kendisi veritabanında saklanmaz; sadece özeti saklanır (şifrelerde olduğu gibi).
    [StringLength(64)]
    public string? McpAnahtarOzeti { get; set; }

    public DateTime? McpAnahtarTarihi { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
