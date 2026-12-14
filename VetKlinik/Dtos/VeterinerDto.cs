namespace VetKlinik.Dtos;

// Veteriner hekim bilgisi. Uzmanlık alanları ve verebildiği hizmetler sadece adlarıyla listelenir.
public record VeterinerDto(int Id, string AdSoyad, string? Unvan, List<string> Uzmanliklar, List<string> Hizmetler);

// Seçilen gün ve hizmet için müsait hekim ve boş başlangıç saatleri.
// Randevu sayfası (jQuery) bu biçimi bekler: [{ "veterinerId": 1, "veterinerAdi": "...", "unvan": "...", "saatler": ["2026-12-10T09:00:00", ...] }]
public record UygunHekimDto(int VeterinerId, string VeterinerAdi, string? Unvan, List<DateTime> Saatler);
