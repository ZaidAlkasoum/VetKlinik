using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Veteriner hekimlerin uzmanlık alanları: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
