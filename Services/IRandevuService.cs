using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public interface IRandevuService
{
    Task<IslemSonucu<Randevu>> RandevuOlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicZamani,
        string isteyenKullaniciId,
        bool adminMi = false);

    Task<IslemSonucu<bool>> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu = null);
}