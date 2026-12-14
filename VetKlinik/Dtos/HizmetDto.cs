namespace VetKlinik.Dtos;

// API, Hizmet entity'si yerine bu sade nesneyi döndürür (ilişkili listeler ve iç alanlar dışarı açılmaz).
public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, bool Aktif);
