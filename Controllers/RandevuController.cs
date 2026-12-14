using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;
using VeterinerSistemi.Services;

namespace VeterinerSistemi.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRandevuService _randevuService;
    private readonly IHayvanAsiService _hayvanAsiService;
    private readonly IKlinikHizmetService _klinikHizmetService;

    public RandevuController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        IRandevuService randevuService,
        IHayvanAsiService hayvanAsiService,
        IKlinikHizmetService klinikHizmetService)
    {
        _context = context;
        _userManager = userManager;
        _randevuService = randevuService;
        _hayvanAsiService = hayvanAsiService;
        _klinikHizmetService = klinikHizmetService;
    }

    private string AktifKullaniciId() => _userManager.GetUserId(User) ?? string.Empty;
    private bool AdminMi() => User.IsInRole("Admin");

    public async Task<IActionResult> Index()
    {
        var userId = AktifKullaniciId();
        var query = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (!AdminMi())
            query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);

        var liste = await query.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        await FormListeleriniYukleAsync();
        return View(new Randevu { BaslangicZamani = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangicZamani)
    {
        var sonuc = await _randevuService.RandevuOlusturAsync(
            evcilHayvanId,
            hizmetId,
            veterinerId,
            baslangicZamani,
            AktifKullaniciId(),
            AdminMi());

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
            await FormListeleriniYukleAsync(evcilHayvanId, hizmetId, veterinerId);
            return View(new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                BaslangicZamani = baslangicZamani
            });
        }

        TempData["Basari"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Onaylandığında listenizde güncellenecektir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();

        if (!AdminMi() && randevu.EvcilHayvan?.SahipId != AktifKullaniciId())
            return Forbid();

        randevu.Durum = RandevuDurumu.Reddedildi;
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FormListeleriniYukleAsync(int? hayvanId = null, int? hizmetId = null, int? veterinerId = null)
    {
        var hayvanlar = await _hayvanAsiService.KullaniciHayvanlariniGetirAsync(AktifKullaniciId(), AdminMi());
        var hizmetler = await _klinikHizmetService.TumHizmetleriGetirAsync();
        var veterinerler = await _klinikHizmetService.TumVeterinerleriGetirAsync();

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
        ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new
        {
            h.Id,
            Ad = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:C0})"
        }), "Id", "Ad", hizmetId);
        ViewBag.Veterinerler = new SelectList(veterinerler.Select(v => new
        {
            v.Id,
            Ad = $"{v.AdSoyad} - {v.UzmanlikAlani}"
        }), "Id", "Ad", veterinerId);
    }
}