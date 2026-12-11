using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public class RandevuService : IRandevuService
{
    private readonly AppDbContext _context;

    public RandevuService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicZamani,
        string isteyenKullaniciId,
        bool adminMi = false)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId);
        if (hayvan == null)
            return IslemSonucu<Randevu>.Hata("Seçilen evcil hayvan bulunamadı.");

        if (!adminMi && hayvan.SahipId != isteyenKullaniciId)
            return IslemSonucu<Randevu>.Hata("Başka bir kullanıcıya ait evcil hayvan için randevu oluşturamazsınız.");

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null || hizmet.Klinik == null)
            return IslemSonucu<Randevu>.Hata("Seçilen hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return IslemSonucu<Randevu>.Hata("Seçilen veteriner hekim bulunamadı.");

        if (veteriner.KlinikId != hizmet.KlinikId)
            return IslemSonucu<Randevu>.Hata("Seçilen veteriner hekim bu hizmetin bulunduğu klinikte görev yapmıyor.");

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            return IslemSonucu<Randevu>.Hata("Seçilen veteriner hekim bu hizmeti sunmamaktadır.");

        var bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);
        var basSaat = baslangicZamani.TimeOfDay;
        var bitSaat = bitisZamani.TimeOfDay;

        if (bitisZamani.Date != baslangicZamani.Date)
            return IslemSonucu<Randevu>.Hata("Randevu aynı gün içinde bitmelidir.");

        if (basSaat < hizmet.Klinik.AcilisSaati || bitSaat > hizmet.Klinik.KapanisSaati)
            return IslemSonucu<Randevu>.Hata($"Randevu saati klinik çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışındadır.");

        if (basSaat < veteriner.MusaitlikBaslangic || bitSaat > veteriner.MusaitlikBitis)
            return IslemSonucu<Randevu>.Hata($"Randevu saati hekimin müsaitlik saatleri ({veteriner.MusaitlikBaslangic:hh\\:mm} - {veteriner.MusaitlikBitis:hh\\:mm}) dışındadır.");

        var gunBas = baslangicZamani.Date;
        var gunBit = gunBas.AddDays(1);

        var mevcutRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.BaslangicZamani >= gunBas
                     && r.BaslangicZamani < gunBit
                     && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var cakisan = mevcutRandevular.FirstOrDefault(r =>
        {
            var rBas = r.BaslangicZamani;
            var rBit = r.BaslangicZamani.AddMinutes(r.SureDakika);
            return baslangicZamani < rBit && bitisZamani > rBas;
        });

        if (cakisan != null)
        {
            var cBas = cakisan.BaslangicZamani.ToString("HH:mm");
            var cBit = cakisan.BaslangicZamani.AddMinutes(cakisan.SureDakika).ToString("HH:mm");
            return IslemSonucu<Randevu>.Hata($"Seçilen saat aralığı ({baslangicZamani:HH:mm} - {bitisZamani:HH:mm}), hekimin {cBas} - {cBit} arasındaki mevcut randevusuyla çakışıyor.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = baslangicZamani,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return IslemSonucu<Randevu>.Basari(randevu);
    }

    public async Task<IslemSonucu<bool>> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu = null)
    {
        var randevu = await _context.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return IslemSonucu<bool>.Hata("Randevu bulunamadı.");

        randevu.Durum = yeniDurum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
            randevu.MuayeneNotu = muayeneNotu.Trim();

        await _context.SaveChangesAsync();
        return IslemSonucu<bool>.Basari(true);
    }
}