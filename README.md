# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B241210561 |
| **Ad Soyad** | Zaid Alkasoum |
| **Ders Grubu** | B grubu, 1. öğretim |
| **GitHub** | https://github.com/ZaidAlkasoum/VetKlinik |

Sakarya Üniversitesi, Web Programlama dersi — 2026-2027 Güz dönemi proje ödevi.

## Proje hakkında

VetKlinik, tek bir veteriner kliniği için geliştirilen bir randevu ve hasta takip sistemidir. ASP.NET Core MVC (.NET 10) ile yazılmaktadır.

Sistemde:

- Kliniğin çalışma saatleri ve sunduğu hizmetler (süre ve ücretleriyle) tanımlanır.
- Veteriner hekimler; uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleriyle kaydedilir.
- Hayvan sahipleri üye olur, evcil hayvanlarını ekler ve aşı karnelerini takip eder.
- Randevular hekimin müsaitliği ve diğer randevular kontrol edilerek "Bekliyor" durumunda oluşturulur; hekim veya admin onaylar ya da reddeder.
- Veriler bir REST API üzerinden de sunulur.
- Bir MCP (Model Context Protocol) sunucusu sayesinde yapay zekâ asistanları uygulamanın araçlarını çağırabilir (ör. "Pamuk'un bir sonraki aşısı ne zaman?").

## Roller

| Rol | Yetkiler |
|---|---|
| **Admin** | Hizmet, hekim, çalışma saati ve tüm kayıtların yönetimi; randevu onayı; raporlar |
| **Veteriner** | Kendi randevularını onaylama/reddetme, muayene notu ve aşı kaydı girme |
| **Üye** | Evcil hayvan ekleme, aşı karnesini görme, randevu alma ve iptal etme |

## Kullanılan teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- SQL Server, Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

> Veritabanı modeli (ER diyagramı), ekran görüntüleri, REST API uçları ve MCP araçları proje ilerledikçe bu dosyaya eklenecektir.
