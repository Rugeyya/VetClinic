using System.ComponentModel.DataAnnotations;

namespace VeterinerSistemi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [StringLength(30)]
    public string? Telefon { get; set; }

    [Required]
    public TimeSpan AcilisSaati { get; set; } = new(9, 0, 0);

    [Required]
    public TimeSpan KapanisSaati { get; set; } = new(19, 0, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}