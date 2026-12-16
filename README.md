# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B241210561 |
| **Ad Soyad** | Zaid Alkasoum |
| **Ders Grubu** | B grubu, 1. öğretim |
| **GitHub** | https://github.com/ZaidAlkasoum/VetKlinik |

Sakarya Üniversitesi, Web Programlama dersi — 2026-2027 Güz dönemi proje ödevi.

## İçindekiler

1. [Proje hakkında](#proje-hakkında)
2. [Özellikler](#özellikler)
3. [Kullanılan teknolojiler](#kullanılan-teknolojiler)
4. [Veritabanı modeli (ER diyagramı)](#veritabanı-modeli-er-diyagramı)
5. [Ekran görüntüleri](#ekran-görüntüleri)
6. [REST API](#rest-api)
7. [MCP sunucusu (yapay zekâ entegrasyonu)](#mcp-sunucusu-yapay-zekâ-entegrasyonu)
8. [Mimari ve proje yapısı](#mimari-ve-proje-yapısı)
9. [Güvenlik ve yetkilendirme](#güvenlik-ve-yetkilendirme)
10. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
11. [Test hesapları](#test-hesapları)
12. [Birim testleri](#birim-testleri)

## Proje hakkında

VetKlinik, tek bir veteriner kliniği için geliştirilmiş bir randevu ve hasta takip sistemidir. ASP.NET Core MVC (.NET 10) ile yazılmıştır.

- Klinik, çalışma saatlerini ve sunduğu hizmetleri (süre ve ücretleriyle) tanımlar.
- Veteriner hekimler uzmanlık alanları, verebildikleri hizmetler ve haftalık müsaitlik saatleriyle kaydedilir.
- Hayvan sahipleri üye olur, evcil hayvanlarını ekler, aşı karnelerini takip eder ve randevu alır.
- Randevu, hekimin müsaitliği ve diğer randevular kontrol edilerek **"Bekliyor"** durumunda oluşur. Hekim veya admin onaylar ya da reddeder.
- Tamamlanan randevuya hekim muayene notu yazar.
- Aynı veriler bir **REST API** üzerinden de sunulur.
- Bir **MCP sunucusu**, yapay zekâ asistanlarının uygulamanın araçlarını çağırmasını sağlar. Hayvan sahibi asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda cevap doğrudan bu uygulamadan gelir.

## Özellikler

### Üye (hayvan sahibi)
- Kayıt olma, giriş yapma, profil sayfası
- Birden fazla evcil hayvan ekleme, düzenleme, silme. Tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf tutulur.
- Aşı karnesi: geçmiş aşılar, yaklaşan dozlar ve tarihi geçen dozlar
- Randevu alma: hayvan, hizmet ve gün seçilince o hizmeti veren hekimlerin boş saatleri listelenir.
- Randevularım: durum takibi, bekleyen veya onaylı randevuyu iptal etme
- MCP erişim anahtarı oluşturma (yapay zekâ asistanını bağlamak için)

### Veteriner
- Bugünün ve haftanın randevularını gösteren panel
- Kendi randevularını onaylama veya gerekçe yazarak reddetme
- Muayene notu girme (randevu "Tamamlandı" olur)
- Randevudaki hayvana aşı kaydı ekleme

### Admin
- Özet panel: bugünkü randevular, onay bekleyenler, aylık ciro
- Hizmetler, uzmanlık alanları, çalışma saatleri ve veterinerler (müsaitlik saatleri dahil) için tam CRUD
- Randevular, evcil hayvanlar ve aşı kayıtları için tam CRUD; randevu onay/ret
- Kullanıcı listesi
- Hizmet raporu: hizmet türüne göre randevu sayısı ve ciro

### Randevu kuralları
Randevu kaydedilmeden önce `RandevuService` şunları kontrol eder. Uygun değilse kullanıcıya nedenini açıklayan bir mesaj döner.

1. Tarih geçmişte olamaz.
2. Klinik o gün açık olmalı ve randevu çalışma saatleri içinde kalmalı.
3. Hekim aktif olmalı ve seçilen hizmeti verebilmeli.
4. Randevu, **hizmet süresi dahil**, hekimin o günkü müsaitlik aralığına sığmalı.
5. Hekimin başka bir randevusuyla çakışmamalı. Çakışma hesabı hizmet süresiyle yapılır: `yeniBaşlangıç < mevcutBitiş` ve `mevcutBaşlangıç < yeniBitiş`. Reddedilen veya iptal edilen randevular hesaba katılmaz.
6. Aynı hayvanın aynı saatte başka bir randevusu olmamalı.

Hizmetin süresi ve ücreti randevu anında randevuya kopyalanır. Böylece hizmetin fiyatı sonradan değişse de eski randevuların bilgisi bozulmaz.

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | SQL Server, Entity Framework Core 10 (Code First, Migration), LINQ |
| Kimlik | ASP.NET Core Identity (rol bazlı yetkilendirme) |
| API | ASP.NET Core Web API, Swagger (Swashbuckle) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK), Streamable HTTP |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |
| Test | xUnit, SQLite (bellek içi) |

## Veritabanı modeli (ER diyagramı)

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici ||--o| Veteriner : "giriş hesabı"
    EvcilHayvan ||--o{ AsiKaydi : "aşı kayıtları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "üstlenir"
    Hizmet ||--o{ Randevu : "hizmet türü"
    Veteriner ||--o{ Musaitlik : "müsaitlik saatleri"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlık alanları"
    Veteriner |o--o{ AsiKaydi : "uygular"

    Kullanici {
        string Id PK
        string Email
        string AdSoyad
        string McpAnahtarOzeti "SHA-256 özeti"
        datetime McpAnahtarTarihi
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
        string Notlar
        int VeterinerId FK
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Unvan
        string Telefon
        string Biyografi
        bool Aktif
        string KullaniciId FK
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika "randevu anındaki süre"
        decimal Ucret "randevu anındaki ücret"
        string Durum "Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi"
        string SahipNotu
        string RetNedeni
        string MuayeneNotu
        datetime OlusturmaTarihi
    }
    CalismaSaati {
        int Id PK
        int Gun "benzersiz"
        bool Acik
        time Acilis
        time Kapanis
    }
```

| Tablo | Açıklama |
|---|---|
| `AspNetUsers` (Kullanici) | Identity kullanıcıları; roller `AspNetRoles` tablosunda: **Admin**, **Veteriner**, **Uye** |
| `Veterinerler` | Hekim bilgileri; her hekimin bir giriş hesabı vardır |
| `UzmanlikAlanlari`, `Hizmetler` | Hekimlerle çoka-çok ilişkili (EF Core ara tabloları otomatik oluşturur) |
| `Musaitlikler` | Hekimin haftanın günlerine göre çalışma aralıkları |
| `CalismaSaatleri` | Kliniğin her gün için açılış/kapanış saati |
| `EvcilHayvanlar`, `AsiKayitlari` | Hayvan bilgileri ve aşı karnesi |
| `Randevular` | Randevular; durum metin olarak saklanır |

Silme kuralları: Bir hayvan silinince randevuları ve aşı kayıtları da silinir (cascade). Randevusu olan hekim veya hizmet silinemez (restrict). Aşıyı uygulayan hekim silinirse aşı kaydı kalır, hekim alanı boşalır (set null).

## Ekran görüntüleri

### Ziyaretçi
**Ana sayfa:** çalışma saatleri, hizmetler, ücretler ve hekimler
![Ana sayfa](docs/ekranlar/01-ana-sayfa.png)

**Üye olma**
![Üye ol](docs/ekranlar/02-uye-ol.png)

### Üye
**Hayvanlarım**
![Hayvanlarım](docs/ekranlar/03-hayvanlarim.png)

**Evcil hayvan detayı ve aşı karnesi:** sıradaki aşı, tarihi geçen dozlar, aşı geçmişi
![Aşı karnesi](docs/ekranlar/04-asi-karnesi.png)

**Randevu alma:** boş saatler REST API'den (`/api/veterinerler/uygun`) gelir. Hekimin dolu saatleri, hizmet süresi hesaba katılarak listeden çıkarılır.
![Randevu al](docs/ekranlar/05-randevu-al.png)

**Randevularım**
![Randevularım](docs/ekranlar/06-randevularim.png)

**Profil ve MCP anahtarı**
![Profil](docs/ekranlar/07-profil-mcp-anahtari.png)

### Veteriner
**Veteriner paneli**
![Hekim paneli](docs/ekranlar/08-hekim-paneli.png)

**Randevu onay/ret, hayvan bilgileri ve aşı özeti**
![Hekim randevu detayı](docs/ekranlar/09-hekim-randevu-onay.png)

### Admin
**Yönetim paneli**
![Admin paneli](docs/ekranlar/10-admin-paneli.png)

**Veteriner düzenleme:** uzmanlık alanları ve verebildiği hizmetler
![Veteriner düzenle](docs/ekranlar/11-admin-veteriner-duzenle.png)

**Veteriner detayı ve müsaitlik saatleri**
![Veteriner müsaitlik](docs/ekranlar/12-admin-veteriner-musaitlik.png)

**Tüm randevular**
![Admin randevular](docs/ekranlar/13-admin-randevular.png)

**Hizmet raporu (randevu sayısı ve ciro)**
![Raporlar](docs/ekranlar/14-admin-raporlar.png)

## REST API

API, `/api` altındadır ve her zaman entity yerine **DTO** döndürür. Swagger arayüzü: `http://localhost:5095/swagger`

![Swagger](docs/ekranlar/15-swagger.png)

### Uçlar

| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/hizmetler?aktif=true` | Herkes | Hizmetleri listeler |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet (yoksa 404) |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Herkes | Tüm aktif hekimler; uzmanlık alanına ve hizmete göre filtrelenebilir |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim (yoksa 404) |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatler |
| GET | `/api/evcilhayvanlar` | Giriş gerekli | Üye kendi hayvanlarını, admin ve veteriner tüm hayvanları görür |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Giriş gerekli | Hayvanın aşı geçmişi, yaklaşan ve geciken aşıları |
| GET | `/api/randevular?durum=` | Giriş gerekli | Kullanıcının görmeye yetkili olduğu randevular |
| GET | `/api/randevular/{id}` | Giriş gerekli | Tek randevu |
| POST | `/api/randevular` | Üye | Yeni randevu talebi ("Bekliyor"); başarılıysa **201 Created** |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro |

Kimlik doğrulama iki yolla yapılır: tarayıcıdaki oturum çerezi ya da profil sayfasında üretilen kişisel anahtar (`Authorization: Bearer vk_...`).

Kullanılan durum kodları:
- **200** başarılı
- **201** oluşturuldu
- **400** geçersiz istek veya randevu çakışması
- **401** giriş yapılmamış
- **403** rol yetkisi yok
- **404** kayıt yok ya da kullanıcının değil

Başka bir üyenin hayvanı istendiğinde **404** döner. Böylece kaydın var olup olmadığı da belli edilmez.

### Örnek 1: uygun hekim ve saatler (LINQ filtreleme)

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-09
```

Cevap: **200 OK**

```json
[
  {
    "veterinerId": 1,
    "veterinerAdi": "Ayşe Yılmaz",
    "unvan": "Uzm. Vet. Hekim",
    "saatler": ["2026-12-09T09:00:00", "2026-12-09T09:15:00", "2026-12-09T09:30:00", "2026-12-09T10:15:00", "..."]
  },
  {
    "veterinerId": 2,
    "veterinerAdi": "Mehmet Demir",
    "unvan": "Vet. Hekim",
    "saatler": ["2026-12-09T10:00:00", "2026-12-09T10:15:00", "2026-12-09T10:30:00", "..."]
  }
]
```

Ayşe Yılmaz'ın listesinde 09:45 ve 10:00 yok. O gün 10:00–10:15 arası dolu, 30 dakikalık genel muayene 09:45'te başlarsa bu randevuyla çakışır.

### Örnek 2: randevu oluşturma (201 Created)

```http
POST /api/randevular
Authorization: Bearer vk_...
Content-Type: application/json

{
  "evcilHayvanId": 2,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-09T14:00:00",
  "sahipNotu": "Son günlerde iştahı az."
}
```

Cevap: **201 Created**, `Location: http://localhost:5095/api/randevular/9`

```json
{
  "id": 9,
  "evcilHayvanId": 2,
  "evcilHayvanAdi": "Karabaş",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Ayşe Yılmaz",
  "baslangic": "2026-12-09T14:00:00",
  "bitis": "2026-12-09T14:30:00",
  "sureDakika": 30,
  "ucret": 600.00,
  "durum": "Bekliyor",
  "durumAdi": "Bekliyor",
  "sahipNotu": "Son günlerde iştahı az.",
  "retNedeni": null,
  "muayeneNotu": null
}
```

### Örnek 3: çakışan randevu (400 Bad Request)

Aynı hekime 14:15'e randevu istendiğinde 14:00–14:30 arasındaki randevuyla çakışır.

Cevap: **400 Bad Request**

```json
{
  "mesaj": "Ayşe Yılmaz 09.12.2026 14:00 - 14:30 arasında başka bir randevuda. Seçtiğiniz hizmet 30 dakika sürdüğü için bu saat onunla çakışıyor."
}
```

### Örnek 4: başka üyenin hayvanı (404 Not Found)

3 numaralı hayvan başka bir üyeye ait:

```http
GET /api/evcilhayvanlar/3/asilar
Authorization: Bearer vk_...
```

Cevap: **404 Not Found**

```json
{ "mesaj": "Evcil hayvan bulunamadı." }
```

## MCP sunucusu (yapay zekâ entegrasyonu)

Uygulama, resmî **ModelContextProtocol.AspNetCore** paketiyle `http://localhost:5095/mcp` adresinde bir MCP sunucusu (Streamable HTTP) sunar. Claude Desktop, VS Code veya MCP Inspector gibi bir istemci bu adrese bağlanarak aşağıdaki araçları çağırabilir.

### Araçlar

| Araç | Tür | Parametreler | Ne yapar |
|---|---|---|---|
| `hizmetleri_listele` | Okuma | — | Aktif hizmetleri süre ve ücretleriyle listeler |
| `evcil_hayvanlarim` | Okuma | — | Üyenin kayıtlı hayvanlarını listeler |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` | O gün seçilen hizmet için boş olan hekimleri ve saatleri listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | Hayvanın geçmiş, yaklaşan ve geciken aşılarını döner; `ozet` alanı kısa cevabı içerir |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat`, `not` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar |
| `randevularim` | Okuma | — | Yaklaşan randevuları ve son 5 geçmiş randevuyu getirir |

### Güvenlik
- `/mcp` ucu yetkilendirme ile korunur ve yalnızca **Üye** rolüne açıktır.
- Üye, profil sayfasından kişisel bir erişim anahtarı (`vk_...`) üretir. Anahtar yalnızca bir kez gösterilir, veritabanında **SHA-256 özeti** olarak saklanır ve istenince silinebilir.
- İstemci her istekte `Authorization: Bearer vk_...` başlığını gönderir.
- Araçlar, anahtarın sahibi olan kullanıcının kimliğiyle çalışır ve **yalnızca o üyenin hayvanlarını ve randevularını** görür. Başka birinin hayvan adı verilirse "bulunamadı" cevabı döner.
- Araçlar MVC sayfaları ve REST API ile **aynı servis katmanını** (`RandevuService`, `AsiService`) kullanır. İş kuralları tek yerde yazılıdır.

### Bağlanma

**MCP Inspector:**
1. `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
2. **Add Servers → Add manually** seçin; Transport: `streamable-http`, URL: `http://localhost:5095/mcp`.
3. Sunucunun **Settings → Custom Headers** bölümüne `Authorization` = `Bearer vk_...` ekleyin ve bağlanın.

**VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5095/mcp",
      "headers": { "Authorization": "Bearer vk_..." }
    }
  }
}
```

### MCP Inspector'dan çağrılar

**`asi_takvimi`** — "Pamuk'un bir sonraki aşısı ne zaman?" sorusunun cevabı `ozet` alanında: *"Pamuk için sıradaki aşı Kuduz, tarih: 2026-12-18 (10 gün sonra)."*
![MCP asi_takvimi](docs/ekranlar/16-mcp-inspector-asi-takvimi.png)

**`randevu_olustur`** — veri yazan araç; randevu "Bekliyor" durumunda oluşturuldu
![MCP randevu_olustur](docs/ekranlar/17-mcp-inspector-randevu-olustur.png)

## Mimari ve proje yapısı

```mermaid
flowchart LR
    T[Tarayıcı<br/>MVC sayfaları] --> S
    A[REST API istemcisi] --> S
    M[Yapay zekâ asistanı<br/>MCP istemcisi] --> S
    S[Servis katmanı<br/>RandevuService · AsiService · RaporService] --> D[(SQL Server<br/>EF Core)]
```

```
VetKlinik/
├── Areas/Admin/        Yönetim paneli (tanımlar, kayıtlar, raporlar)
├── Areas/Hekim/        Veteriner paneli (onay/ret, muayene notu, aşı kaydı)
├── Controllers/        Üye sayfaları: hesap, evcil hayvanlar, randevular
├── Controllers/Api/    REST API uçları
├── Dtos/               API'nin döndürdüğü veri nesneleri
├── Mcp/                MCP araçları (KlinikAraclari)
├── Services/           İş kuralları: RandevuService, AsiService, RaporService, McpAnahtarService
├── Models/             Entity sınıfları
├── Data/               AppDbContext, migration'lar, örnek veriler (SeedData)
├── Guvenlik/           MCP anahtar doğrulaması, Türkçe Identity mesajları
├── Altyapi/            Türkçe doğrulama mesajları
├── ViewModels/         Form ve sayfa modelleri
├── Views/              Razor görünümleri
└── wwwroot/            CSS, JavaScript, Bootstrap, jQuery
VetKlinik.Tests/        xUnit birim testleri
```

## Güvenlik ve yetkilendirme

- **Roller:** Admin, Veteriner, Uye. Admin ve Hekim alanları `[Authorize(Roles = ...)]` ile korunur.
- **Veri sahipliği:** Üyenin sayfaları, API ve MCP sorguları her zaman giriş yapan kullanıcının kimliğine göre filtrelenir. Adres çubuğunda id değiştirerek başka bir üyenin hayvanı veya randevusu açılmaya çalışılırsa **404** döner. Veteriner yalnızca kendi randevularını görür ve onaylar.
- **Doğrulama:** Hem istemci tarafında (jQuery Validation) hem sunucu tarafında (DataAnnotations, `IValidatableObject`, servis kuralları) yapılır. Mesajlar Türkçedir.
- **Formlar:** Anti-forgery token kullanılır. Düzenleme işlemlerinde id rotadan alınır (`[FromRoute]`), formdan gelen id'ye güvenilmez.
- **Gizli bilgiler:** Depoda parola veya API anahtarı yoktur. Veritabanına Windows kimlik doğrulamasıyla bağlanılır. MCP anahtarları yalnızca özet olarak saklanır.

## Kurulum ve çalıştırma

**Gereksinimler**
- .NET 10 SDK
- SQL Server (Developer veya Express)
- İsteğe bağlı: Visual Studio 2022/2026, MCP Inspector için Node.js

**Adımlar**

```bash
git clone https://github.com/ZaidAlkasoum/VetKlinik.git
cd VetKlinik
dotnet run --project VetKlinik
```

Uygulama `http://localhost:5095` adresinde açılır. İlk çalıştırmada:
- veritabanı (`VetKlinikDb`) oluşturulur,
- migration'lar uygulanır,
- örnek veriler eklenir: roller, admin, 3 veteriner, 2 üye, 4 hayvan, aşı kayıtları ve randevular.

Bağlantı dizesi `VetKlinik/appsettings.json` dosyasındadır (`Server=.;Database=VetKlinikDb;Trusted_Connection=True;...`). LocalDB kullanılacaksa `Server=(localdb)\\MSSQLLocalDB` yazılabilir.

Visual Studio ile: `VetKlinik.sln` dosyasını açıp **F5**'e basın.

## Test hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `b241210561@sakarya.edu.tr` | `sau` |
| Veteriner | `ayse.yilmaz@vetklinik.com` | `vet123` |
| Veteriner | `mehmet.demir@vetklinik.com` | `vet123` |
| Veteriner | `zeynep.kaya@vetklinik.com` | `vet123` |
| Üye | `uye@vetklinik.com` (Pamuk, Karabaş) | `uye123` |
| Üye | `uye2@vetklinik.com` (Limon, Boncuk) | `uye123` |

## Birim testleri

```bash
dotnet test
```

`VetKlinik.Tests` projesi 17 xUnit testi içerir. Testler SQLite bellek içi veritabanı ve sabit bir saat kullanır, bu yüzden sonuçlar çalıştırılan güne bağlı değildir. Test edilen kurallar:
- uygun saatlerin hizmet süresi ve mevcut randevular dikkate alınarak hesaplanması
- çakışma mesajları, geçmiş saat ve müsaitlik dışı randevunun reddedilmesi
- hekimin vermediği hizmetin reddedilmesi
- başka üyenin hayvanı için randevu alınamaması
- randevuyu sadece ilgili hekimin onaylayabilmesi
- aşı takviminde yaklaşan, geciken ve yenilenen dozların ayrılması
