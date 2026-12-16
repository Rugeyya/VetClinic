using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerSistemi.Services;

namespace VeterinerSistemi.Mcp;

[McpServerToolType]
public class VeterinerMcpTools
{
    private readonly IKlinikHizmetService _klinikHizmetService;
    private readonly IHayvanAsiService _hayvanAsiService;
    private readonly IRandevuService _randevuService;

    public VeterinerMcpTools(
        IKlinikHizmetService klinikHizmetService,
        IHayvanAsiService hayvanAsiService,
        IRandevuService randevuService)
    {
        _klinikHizmetService = klinikHizmetService;
        _hayvanAsiService = hayvanAsiService;
        _randevuService = randevuService;
    }

    [McpServerTool, Description("Klinikte görev yapan veteriner hekimleri, uzmanlık alanlarını ve verebildikleri hizmetleri listeler.")]
    public async Task<object> TumVeterinerleriListele(
        [Description("İsteğe bağlı klinik ID filtresi")] int? klinikId = null,
        [Description("İsteğe bağlı hizmet ID filtresi")] int? hizmetId = null)
    {
        var liste = await _klinikHizmetService.TumVeterinerleriGetirAsync(klinikId, hizmetId);
        return liste.Select(v => new
        {
            v.Id,
            v.AdSoyad,
            v.UzmanlikAlani,
            Klinik = v.Klinik?.Ad,
            Musaitlik = $"{v.MusaitlikBaslangic:hh\\:mm} - {v.MusaitlikBitis:hh\\:mm}",
            Hizmetler = v.VeterinerHizmetler.Where(vh => vh.Hizmet != null).Select(vh => vh.Hizmet!.Ad).ToList()
        }).ToList();
    }

    [McpServerTool, Description("Belirli bir hizmet ve tarih (YYYY-MM-DD) için uygun veteriner ve saat slotlarını getirir.")]
    public async Task<object> UygunSaatleriGetir(
        [Description("Hizmet ID")] int hizmetId,
        [Description("Tarih (YYYY-MM-DD formatında)")] string tarih,
        [Description("İsteğe bağlı veteriner ID filtresi")] int? veterinerId = null)
    {
        if (!DateOnly.TryParse(tarih, out var gun))
            return new { basarili = false, mesaj = "Geçersiz tarih formatı. YYYY-MM-DD kullanın." };

        var slotlar = await _klinikHizmetService.UygunSaatleriGetirAsync(hizmetId, gun, veterinerId);
        return slotlar.Select(s => new
        {
            s.VeterinerId,
            s.VeterinerAdSoyad,
            s.UzmanlikAlani,
            s.KlinikAd,
            s.BaslangicZamani,
            s.BitisZamani,
            s.SureDakika,
            s.Ucret
        }).ToList();
    }

    [McpServerTool, Description("Evcil hayvan adına göre aşı kayıtlarını ve yaklaşan dozları getirir.")]
    public async Task<object> AsiTakvimiSorgula(
        [Description("Evcil hayvan adı")] string hayvanAdi,
        [Description("İsteğe bağlı isteyen kullanıcı ID'si")] string? isteyenKullaniciId = null,
        [Description("Admin yetkisi var mı")] bool adminMi = false)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return new { basarili = false, mesaj = "Hayvan adı boş olamaz." };

        return await _hayvanAsiService.AsiTakvimiGetirAsync(hayvanAdi, isteyenKullaniciId, adminMi);
    }

    [McpServerTool, Description("Kimliği doğrulanmış kullanıcı adına (veya admin yetkisiyle) çakışma kontrolü yaparak yeni randevu oluşturur.")]
    public async Task<object> RandevuOlustur(
        [Description("İşlemi yapan kullanıcının Identity ID değeri")] string kullaniciId,
        [Description("Evcil hayvan ID")] int evcilHayvanId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Veteriner hekim ID")] int veterinerId,
        [Description("Başlangıç zamanı (ISO veya YYYY-MM-DDTHH:mm)")] DateTime baslangicZamani,
        [Description("Admin yetkisi var mı")] bool adminMi = false)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
            return new { basarili = false, yetkiHatasi = true, mesaj = "Yetkisiz erişim: Geçerli bir kullanıcı kimliği gereklidir." };

        var sonuc = await _randevuService.RandevuOlusturAsync(
            evcilHayvanId,
            hizmetId,
            veterinerId,
            baslangicZamani,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili || sonuc.Veri == null)
            return new { basarili = false, mesaj = sonuc.HataMesaji };

        return new
        {
            basarili = true,
            randevuId = sonuc.Veri.Id,
            durum = sonuc.Veri.Durum.ToString(),
            baslangicZamani = sonuc.Veri.BaslangicZamani,
            sureDakika = sonuc.Veri.SureDakika,
            ucret = sonuc.Veri.Ucret
        };
    }
}