using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;

namespace VeterinerSistemi.Services;

public class HayvanAsiService : IHayvanAsiService
{
    private readonly AppDbContext _context;

    public HayvanAsiService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<EvcilHayvan>> KullaniciHayvanlariniGetirAsync(string kullaniciId, bool tumu = false)
    {
        var query = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (!tumu)
            query = query.Where(e => e.SahipId == kullaniciId);

        return await query.OrderBy(e => e.Ad).ToListAsync();
    }

    public async Task<EvcilHayvan?> HayvanDetayGetirAsync(int hayvanId, string? isteyenKullaniciId = null, bool adminMi = false)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == hayvanId);

        if (hayvan == null) return null;

        if (!adminMi && isteyenKullaniciId != null && hayvan.SahipId != isteyenKullaniciId)
            return null;

        return hayvan;
    }

    public async Task<List<AsiDurumDto>> AsiTakvimiGetirAsync(string hayvanAdi, string? isteyenKullaniciId = null, bool adminMi = false)
    {
        var normalAd = hayvanAdi.Trim().ToLower();

        var query = _context.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower().Contains(normalAd));

        if (!adminMi && isteyenKullaniciId != null)
            query = query.Where(a => a.EvcilHayvan!.SahipId == isteyenKullaniciId);

        var bugun = DateTime.Today;
        var otuzGunSonra = bugun.AddDays(30);

        var kayitlar = await query
            .OrderBy(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
            .ToListAsync();

        return kayitlar.Select(a => new AsiDurumDto
        {
            AsiKaydiId = a.Id,
            AsiAdi = a.AsiAdi,
            YapildigiTarih = a.YapildigiTarih,
            SonrakiDozTarihi = a.SonrakiDozTarihi,
            YaklasanMi = a.SonrakiDozTarihi.HasValue
                && a.SonrakiDozTarihi.Value.Date >= bugun
                && a.SonrakiDozTarihi.Value.Date <= otuzGunSonra
        }).ToList();
    }
}