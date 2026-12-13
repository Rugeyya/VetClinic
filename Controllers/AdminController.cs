using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;

namespace VeterinerSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = await _context.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        return View();
    }

    // --- KLINIK CRUD ---
    public async Task<IActionResult> Klinikler()
        => View(await _context.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync());

    [HttpGet]
    public IActionResult KlinikOlustur() => View(new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikOlustur(Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid) return View(model);

        _context.Klinikler.Add(model);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Klinikler));
    }

    [HttpGet]
    public async Task<IActionResult> KlinikDuzenle(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        return klinik == null ? NotFound() : View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikDuzenle(int id, Klinik model)
    {
        if (id != model.Id) return BadRequest();
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid) return View(model);

        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Klinikler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikSil(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();

        _context.Klinikler.Remove(klinik);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Klinik silindi.";
        return RedirectToAction(nameof(Klinikler));
    }

    // --- HIZMET CRUD ---
    public async Task<IActionResult> Hizmetler()
    {
        var liste = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> HizmetOlustur()
    {
        await KlinikleriSelectListYukleAsync();
        return View(new Hizmet());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetOlustur(Hizmet model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikleriSelectListYukleAsync(model.KlinikId);
            return View(model);
        }

        _context.Hizmetler.Add(model);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetDuzenle(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikleriSelectListYukleAsync(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetDuzenle(int id, Hizmet model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await KlinikleriSelectListYukleAsync(model.KlinikId);
            return View(model);
        }

        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetSil(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    // --- VETERINER CRUD ---
    public async Task<IActionResult> Veterinerler()
    {
        var liste = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerOlustur()
    {
        await KlinikleriSelectListYukleAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return View(new Veteriner());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerOlustur(Veteriner model, int[] seciliHizmetIds)
    {
        if (model.MusaitlikBitis <= model.MusaitlikBaslangic)
            ModelState.AddModelError(nameof(model.MusaitlikBitis), "Müsaitlik bitiş saati başlangıç saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
        {
            await KlinikleriSelectListYukleAsync(model.KlinikId);
            ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        _context.Veterinerler.Add(model);
        await _context.SaveChangesAsync();

        foreach (var hId in seciliHizmetIds.Distinct())
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = model.Id, HizmetId = hId });
        }
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Veteriner hekim eklendi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerDuzenle(int id)
    {
        var vet = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        await KlinikleriSelectListYukleAsync(vet.KlinikId);
        ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetIds = vet.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList();
        return View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerDuzenle(int id, Veteriner model, int[] seciliHizmetIds)
    {
        if (id != model.Id) return BadRequest();
        if (model.MusaitlikBitis <= model.MusaitlikBaslangic)
            ModelState.AddModelError(nameof(model.MusaitlikBitis), "Müsaitlik bitiş saati başlangıç saatinden sonra olmalıdır.");

        var mevcutVet = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (mevcutVet == null) return NotFound();

        if (!ModelState.IsValid)
        {
            await KlinikleriSelectListYukleAsync(model.KlinikId);
            ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            ViewBag.SeciliHizmetIds = seciliHizmetIds.ToList();
            return View(model);
        }

        mevcutVet.AdSoyad = model.AdSoyad;
        mevcutVet.UzmanlikAlani = model.UzmanlikAlani;
        mevcutVet.Ozgecmis = model.Ozgecmis;
        mevcutVet.MusaitlikBaslangic = model.MusaitlikBaslangic;
        mevcutVet.MusaitlikBitis = model.MusaitlikBitis;
        mevcutVet.KlinikId = model.KlinikId;

        _context.VeterinerHizmetler.RemoveRange(mevcutVet.VeterinerHizmetler);
        foreach (var hId in seciliHizmetIds.Distinct())
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = mevcutVet.Id, HizmetId = hId });
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Veteriner hekim güncellendi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerSil(int id)
    {
        var vet = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        _context.VeterinerHizmetler.RemoveRange(vet.VeterinerHizmetler);
        _context.Veterinerler.Remove(vet);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Veteriner hekim silindi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    private async Task KlinikleriSelectListYukleAsync(int? seciliId = null)
    {
        var klinikler = await _context.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliId);
    }
}