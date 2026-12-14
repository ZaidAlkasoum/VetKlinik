using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using VetKlinik.Altyapi;
using VetKlinik.Data;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1) Veritabanı (SQL Server + Entity Framework Core) ----------
// Windows kimlik doğrulaması kullanıldığı için bağlantı dizesinde şifre yoktur.
var baglantiDizesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti")
    ?? throw new InvalidOperationException("'VarsayilanBaglanti' bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(baglantiDizesi, sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// ---------- 2) Kimlik (ASP.NET Core Identity) ----------
builder.Services.AddIdentity<Kullanici, IdentityRole>(o =>
    {
        // Ödevde admin şifresi "sau" istendiği için varsayılan şifre kuralları gevşetildi.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredUniqueChars = 1;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddClaimsPrincipalFactory<KullaniciClaimsFabrikasi>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // API ve MCP isteklerinde giriş sayfasına yönlendirmek yerine 401/403 durum kodu döndür.
    o.Events.OnRedirectToLogin = baglam =>
    {
        if (ApiIstegiMi(baglam.Request)) baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = baglam =>
    {
        if (ApiIstegiMi(baglam.Request)) baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
        else baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
});

// Tarayıcı çerezle, MCP istemcileri ve API çağrıları "Bearer" anahtarla giriş yapar.
// "Karma" şema, isteğe bakıp hangisinin kullanılacağına karar verir.
const string KarmaSema = "Karma";
builder.Services.AddAuthentication(o =>
    {
        o.DefaultScheme = KarmaSema;
        o.DefaultAuthenticateScheme = KarmaSema;
        o.DefaultChallengeScheme = KarmaSema;
        o.DefaultForbidScheme = KarmaSema;
    })
    .AddPolicyScheme(KarmaSema, "Çerez veya erişim anahtarı", o =>
    {
        o.ForwardDefaultSelector = baglam =>
            baglam.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? AnahtarDogrulama.SemaAdi
                : IdentityConstants.ApplicationScheme;
    })
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, AnahtarDogrulama>(AnahtarDogrulama.SemaAdi, null);

builder.Services.AddAuthorization();

// ---------- 3) Servis katmanı: iş kuralları tek yerde (MVC, REST API ve MCP ortak kullanır) ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddScoped<McpAnahtarService>();
builder.Services.AddHttpContextAccessor();

// ---------- 4) MVC + REST API + Swagger ----------
builder.Services.AddControllersWithViews(TurkceDogrulamaMesajlari.Uygula);
// Sayfa kaynağında Türkçe harfler "&#x131;" gibi kodlanmasın, okunur kalsın.
builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "VetKlinik REST API", Version = "v1" });
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "VetKlinik.xml"));
    c.DocInclusionPredicate((_, api) => api.RelativePath?.StartsWith("api/") == true);
});

// ---------- 5) MCP sunucusu (yapay zekâ asistanlarının çağırabileceği araçlar) ----------
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithToolsFromAssembly(); // Mcp klasöründeki [McpServerToolType] sınıfları otomatik bulunur

var app = builder.Build();

// Tarih, saat ve para birimi Türkçe biçimde gösterilir (örn. 01.12.2026, 1.250,00 ₺).
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

// Veritabanını oluştur/güncelle ve başlangıç verilerini ekle
await SeedData.BaslatAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSwagger();
app.UseSwaggerUI(c => c.DocumentTitle = "VetKlinik API");

app.UseHttpsRedirection();
app.UseStaticFiles(); // sonradan yüklenen hayvan fotoğrafları (wwwroot/uploads) için
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli ve Hekim paneli "Area" olarak ayrıldı: /Admin/..., /Hekim/...
app.MapControllerRoute(
        name: "alanlar",
        pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: sadece geçerli erişim anahtarı olan üyeler kullanabilir.
app.MapMcp("/mcp").RequireAuthorization(p => p.RequireAuthenticatedUser().RequireRole(Roller.Uye));

app.Run();

static bool ApiIstegiMi(HttpRequest istek) =>
    istek.Path.StartsWithSegments("/api") || istek.Path.StartsWithSegments("/mcp");

// Test projesinin uygulamaya erişebilmesi için
public partial class Program;
