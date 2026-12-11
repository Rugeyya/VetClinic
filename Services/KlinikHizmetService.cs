using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public class KlinikHizmetService : IKlinikHizmetService
{
    private readonly AppDbContext _context;

    public KlinikHizmetService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Klinik>> TumKlinikleriGetirAsync()
        => await _context.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();

    public async Task<List<Hizmet>> TumHizmetleriGetirAsync(int? klinikId = null)
    {
        var query = _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .AsQueryable();

        if (klinikId.HasValue)
            query = query.Where(h => h.KlinikId == klinikId.Value);

        return await query.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<List<Veteriner>> TumVeterinerleriGetirAsync(int? klinikId = null, int? hizmetId = null)
    {
        var query = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (klinikId.HasValue)
            query = query.Where(v => v.KlinikId == klinikId.Value);

        if (hizmetId.HasValue)
            query = query.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));

        return await query.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public async Task<List<MusaitSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.Klinik == null)
            return [];

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = tarih.ToDateTime(TimeOnly.MaxValue);

        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
            .Where(v => v.KlinikId == hizmet.KlinikId
                     && v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId)
                     && (!veterinerId.HasValue || v.Id == veterinerId.Value))
            .ToListAsync();

        var vetIds = veterinerler.Select(v => v.Id).ToList();

        var mevcutRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => vetIds.Contains(r.VeterinerId)
                     && r.BaslangicZamani >= gunBaslangic
                     && r.BaslangicZamani <= gunBitis
                     && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var slotlar = new List<MusaitSlotDto>();
        var adimDakika = 30;

        foreach (var vet in veterinerler)
        {
            var pencereBas = TimeSpan.FromTicks(Math.Max(hizmet.Klinik.AcilisSaati.Ticks, vet.MusaitlikBaslangic.Ticks));
            var pencereBit = TimeSpan.FromTicks(Math.Min(hizmet.Klinik.KapanisSaati.Ticks, vet.MusaitlikBitis.Ticks));

            var cursor = tarih.ToDateTime(TimeOnly.FromTimeSpan(pencereBas));
            var sonBaslangic = tarih.ToDateTime(TimeOnly.FromTimeSpan(pencereBit)).AddMinutes(-hizmet.SureDakika);

            var vetRandevulari = mevcutRandevular.Where(r => r.VeterinerId == vet.Id).ToList();

            while (cursor <= sonBaslangic)
            {
                var adayBas = cursor;
                var adayBit = cursor.AddMinutes(hizmet.SureDakika);

                bool cakismaVar = vetRandevulari.Any(r =>
                {
                    var rBas = r.BaslangicZamani;
                    var rBit = r.BaslangicZamani.AddMinutes(r.SureDakika);
                    return adayBas < rBit && adayBit > rBas;
                });

                if (!cakismaVar)
                {
                    slotlar.Add(new MusaitSlotDto
                    {
                        VeterinerId = vet.Id,
                        VeterinerAdSoyad = vet.AdSoyad,
                        UzmanlikAlani = vet.UzmanlikAlani,
                        KlinikAd = vet.Klinik?.Ad ?? string.Empty,
                        BaslangicZamani = adayBas,
                        BitisZamani = adayBit,
                        SureDakika = hizmet.SureDakika,
                        Ucret = hizmet.Ucret
                    });
                }

                cursor = cursor.AddMinutes(adimDakika);
            }
        }

        return slotlar.OrderBy(s => s.BaslangicZamani).ThenBy(s => s.VeterinerAdSoyad).ToList();
    }
}