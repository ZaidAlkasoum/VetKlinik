using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Veritabanı bağlamı. IdentityDbContext'ten türediği için kullanıcı/rol tabloları (AspNetUsers vb.) da buradadır.
public class AppDbContext : IdentityDbContext<Kullanici>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tablolarının ayarları için gerekli

        // Veteriner <-> Hizmet (çoka-çok): hangi hekim hangi hizmetleri verebilir
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Veteriner <-> UzmanlikAlani (çoka-çok)
        builder.Entity<Veteriner>()
            .HasMany(v => v.UzmanlikAlanlari)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        // Her veterinerin bir kullanıcı hesabı vardır (bire-bir)
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithOne()
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        // Üye silinirse hayvanları da silinir
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan silinirse randevuları silinir; randevusu olan hekim veya hizmet ise silinemez (Restrict)
        builder.Entity<Randevu>(r =>
        {
            r.HasOne(x => x.EvcilHayvan).WithMany(e => e.Randevular).HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
            r.HasOne(x => x.Veteriner).WithMany(v => v.Randevular).HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Hizmet).WithMany(h => h.Randevular).HasForeignKey(x => x.HizmetId).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.Durum).HasConversion<string>().HasMaxLength(20); // veritabanında "Bekliyor" gibi okunur görünsün
            r.HasIndex(x => new { x.VeterinerId, x.Baslangic }); // çakışma sorgularını hızlandırır
        });

        // Aşıyı yapan hekim silinirse kayıt kalır, hekim alanı boşalır
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.Veteriner)
            .WithMany()
            .HasForeignKey(a => a.VeterinerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CalismaSaati>().HasIndex(c => c.Gun).IsUnique();
        builder.Entity<Kullanici>().HasIndex(k => k.McpAnahtarOzeti).IsUnique().HasFilter("[McpAnahtarOzeti] IS NOT NULL");
    }
}
