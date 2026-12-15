namespace VeterinerSistemi.Dtos;

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string KlinikAd { get; set; } = string.Empty;
    public string MusaitlikAraligi { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = [];
}

public class UygunHekimSlotDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}

public class AsiTakvimRaporDto
{
    public string HayvanAdi { get; set; } = string.Empty;
    public List<AsiKayitOzetDto> GecmisAsilar { get; set; } = [];
    public List<AsiKayitOzetDto> YaklasanAsilar { get; set; } = [];
}

public class AsiKayitOzetDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
}

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}