using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public interface IHayvanAsiService
{
    Task<List<EvcilHayvan>> KullaniciHayvanlariniGetirAsync(string kullaniciId, bool tumu = false);
    Task<EvcilHayvan?> HayvanDetayGetirAsync(int hayvanId, string? isteyenKullaniciId = null, bool adminMi = false);
    Task<List<AsiDurumDto>> AsiTakvimiGetirAsync(string hayvanAdi, string? isteyenKullaniciId = null, bool adminMi = false);
}