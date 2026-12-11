using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public interface IKlinikHizmetService
{
    Task<List<Klinik>> TumKlinikleriGetirAsync();
    Task<List<Hizmet>> TumHizmetleriGetirAsync(int? klinikId = null);
    Task<List<Veteriner>> TumVeterinerleriGetirAsync(int? klinikId = null, int? hizmetId = null);
    Task<List<MusaitSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);
}