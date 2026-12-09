using System.ComponentModel.DataAnnotations;

namespace VeterinerSistemi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Ozgecmis { get; set; }

    [Required]
    public TimeSpan MusaitlikBaslangic { get; set; } = new(9, 0, 0);

    [Required]
    public TimeSpan MusaitlikBitis { get; set; } = new(17, 0, 0);

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string? ApplicationUserId { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}