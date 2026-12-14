namespace VetKlinik.Dtos;

// Hizmet türüne göre randevu sayısı ve ciro raporunun bir satırı. Ciro sadece tamamlanan randevulardan hesaplanır.
public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);
