using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerSistemi.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Aciklama { get; set; }

    [Range(5, 480)]
    public int SureDakika { get; set; } = 30;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 1000000)]
    public decimal Ucret { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}