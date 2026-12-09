using System.ComponentModel.DataAnnotations;

namespace VeterinerSistemi.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
}