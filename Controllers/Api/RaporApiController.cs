using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Dtos;
using VeterinerSistemi.Models;
using VeterinerSistemi.Services;

namespace VeterinerSistemi.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class RaporApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IKlinikHizmetService _klinikHizmetService;

    public RaporApiController(AppDbContext context, IKlinikHizmetService klinikHizmetService)
    {
        _context = context;
        _klinikHizmetService = klinikHizmetService;
    }

    // GET: api/RaporApi/veterinerler?uzmanlik=Cerrahi
    [HttpGet("veterinerler")]
    public async Task<ActionResult<IEnumerable<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik = null)
    {
        var query = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var filtre = uzmanlik.Trim().ToLower();
            query = query.Where(v => v.UzmanlikAlani.ToLower().Contains(filtre));
        }

        var liste = await query
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                KlinikAd = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                MusaitlikAraligi = $"{v.MusaitlikBaslangic:hh\\:mm} - {v.MusaitlikBitis:hh\\:mm}",
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            })
            .ToListAsync();

        return Ok(liste);
    }

    // GET: api/RaporApi/uygun-hekimler?hizmetId=1&tarih=2026-12-20
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<IEnumerable<UygunHekimSlotDto>>> UygunHekimleriGetir(
        [FromQuery] int hizmetId,
        [FromQuery] DateOnly? tarih)
    {
        if (hizmetId <= 0 || tarih == null)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih (YYYY-MM-DD) parametresi gönderilmelidir." });

        var hizmetVarMi = await _context.Hizmetler.AsNoTracking().AnyAsync(h => h.Id == hizmetId);
        if (!hizmetVarMi)
            return NotFound(new { mesaj = $"ID={hizmetId} olan hizmet bulunamadı." });

        var slotlar = await _klinikHizmetService.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
        var dtoList = slotlar.Select(s => new UygunHekimSlotDto
        {
            VeterinerId = s.VeterinerId,
            VeterinerAdSoyad = s.VeterinerAdSoyad,
            UzmanlikAlani = s.UzmanlikAlani,
            BaslangicZamani = s.BaslangicZamani,
            BitisZamani = s.BitisZamani,
            SureDakika = s.SureDakika,
            Ucret = s.Ucret
        }).ToList();

        return Ok(dtoList);
    }

    // GET: api/RaporApi/asi-takvimi?hayvanAdi=Pamuk
    [HttpGet("asi-takvimi")]
    public async Task<ActionResult<AsiTakvimRaporDto>> AsiTakvimiGetir([FromQuery] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return BadRequest(new { mesaj = "hayvanAdi parametresi zorunludur." });

        var aranan = hayvanAdi.Trim().ToLower();
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Ad.ToLower().Contains(aranan));

        if (hayvan == null)
            return NotFound(new { mesaj = $"'{hayvanAdi}' adına sahip evcil hayvan bulunamadı." });

        var bugun = DateTime.Today;
        var otuzGunSonra = bugun.AddDays(30);

        var gecmis = hayvan.AsiKayitlari
            .Where(a => a.YapildigiTarih.Date <= bugun)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKayitOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi
            })
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue
                     && a.SonrakiDozTarihi.Value.Date >= bugun
                     && a.SonrakiDozTarihi.Value.Date <= otuzGunSonra)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiKayitOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi
            })
            .ToList();

        return Ok(new AsiTakvimRaporDto
        {
            HayvanAdi = hayvan.Ad,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        });
    }

    // GET: api/RaporApi/hizmet-ciro-raporu
    [HttpGet("hizmet-ciro-raporu")]
    public async Task<ActionResult<IEnumerable<HizmetCiroRaporDto>>> HizmetCiroRaporuGetir()
    {
        var rapor = await _context.Hizmetler
            .AsNoTracking()
            .Select(h => new HizmetCiroRaporDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                RandevuSayisi = h.Randevular.Count(r => r.Durum != RandevuDurumu.Reddedildi),
                ToplamCiro = h.Randevular
                    .Where(r => r.Durum != RandevuDurumu.Reddedildi)
                    .Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ToListAsync();

        return Ok(rapor);
    }

    // POST: api/RaporApi/asi-kaydi (201 Created örneği)
    [HttpPost("asi-kaydi")]
    public async Task<ActionResult<AsiKayitOzetDto>> AsiKaydiOlustur([FromBody] AsiKaydiOlusturIstekDto istek)
    {
        if (istek.EvcilHayvanId <= 0 || string.IsNullOrWhiteSpace(istek.AsiAdi))
            return BadRequest(new { mesaj = "EvcilHayvanId ve AsiAdi zorunludur." });

        var hayvanVarMi = await _context.EvcilHayvanlar.AnyAsync(e => e.Id == istek.EvcilHayvanId);
        if (!hayvanVarMi)
            return NotFound(new { mesaj = $"ID={istek.EvcilHayvanId} olan evcil hayvan bulunamadı." });

        var kayit = new AsiKaydi
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            AsiAdi = istek.AsiAdi.Trim(),
            YapildigiTarih = istek.YapildigiTarih.Date,
            SonrakiDozTarihi = istek.SonrakiDozTarihi?.Date,
            Notlar = istek.Notlar
        };

        _context.AsiKayitlari.Add(kayit);
        await _context.SaveChangesAsync();

        var sonucDto = new AsiKayitOzetDto
        {
            Id = kayit.Id,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        };

        return CreatedAtAction(nameof(AsiTakvimiGetir), new { hayvanAdi = kayit.AsiAdi }, sonucDto);
    }
}

public class AsiKaydiOlusturIstekDto
{
    public int EvcilHayvanId { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Notlar { get; set; }
}