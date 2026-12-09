using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerSistemi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DogumTarihi { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    [Range(0.05, 500)]
    public decimal Kilo { get; set; }

    [StringLength(300)]
    public string? FotografYolu { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}