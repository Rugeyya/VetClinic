using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;
using VeterinerSistemi.Services;

namespace VeterinerSistemi.Controllers;

[Authorize]
public class HayvanController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHayvanAsiService _hayvanAsiService;
    private readonly IWebHostEnvironment _env;

    public HayvanController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        IHayvanAsiService hayvanAsiService,
        IWebHostEnvironment env)
    {
        _context = context;
        _userManager = userManager;
        _hayvanAsiService = hayvanAsiService;
        _env = env;
    }

    private string AktifKullaniciId() => _userManager.GetUserId(User) ?? string.Empty;
    private bool AdminMi() => User.IsInRole("Admin");

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _hayvanAsiService.KullaniciHayvanlariniGetirAsync(AktifKullaniciId(), AdminMi());
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var mevcut = await _context.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (mevcut == null) return NotFound();

        if (!AdminMi() && mevcut.SahipId != AktifKullaniciId())
            return Forbid();

        var detay = await _hayvanAsiService.HayvanDetayGetirAsync(id, AktifKullaniciId(), AdminMi());
        return detay == null ? NotFound() : View(detay);
    }

    [HttpGet]
    public IActionResult Olustur() => View(new EvcilHayvan());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvan model, IFormFile? fotograf)
    {
        KiloDegeriniDuzenle(model);
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        if (!ModelState.IsValid) return View(model);

        model.SahipId = AktifKullaniciId();
        if (fotograf != null && fotograf.Length > 0)
        {
            model.FotografYolu = await FotografKaydetAsync(fotograf);
        }

        _context.EvcilHayvanlar.Add(model);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();

        if (!AdminMi() && hayvan.SahipId != AktifKullaniciId())
            return Forbid();

        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvan model, IFormFile? fotograf)
    {
        if (id != model.Id) return BadRequest();

        var mevcut = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == id);
        if (mevcut == null) return NotFound();

        if (!AdminMi() && mevcut.SahipId != AktifKullaniciId())
            return Forbid();

        KiloDegeriniDuzenle(model);
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        if (!ModelState.IsValid) return View(model);

        mevcut.Ad = model.Ad;
        mevcut.Tur = model.Tur;
        mevcut.Irk = model.Irk;
        mevcut.DogumTarihi = model.DogumTarihi;
        mevcut.Kilo = model.Kilo;

        if (fotograf != null && fotograf.Length > 0)
        {
            mevcut.FotografYolu = await FotografKaydetAsync(fotograf);
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        if (!AdminMi() && hayvan.SahipId != AktifKullaniciId())
            return Forbid();

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? sonrakiDozTarihi, string? notlar)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId);
        if (hayvan == null) return NotFound();

        if (!AdminMi() && hayvan.SahipId != AktifKullaniciId())
            return Forbid();

        if (string.IsNullOrWhiteSpace(asiAdi))
        {
            TempData["Hata"] = "Aşı adı zorunludur.";
            return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
        }

        if (sonrakiDozTarihi.HasValue && sonrakiDozTarihi.Value.Date < yapildigiTarih.Date)
        {
            TempData["Hata"] = "Bir sonraki doz tarihi, yapıldığı tarihten önce olamaz.";
            return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
        }

        _context.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            YapildigiTarih = yapildigiTarih.Date,
            SonrakiDozTarihi = sonrakiDozTarihi?.Date,
            Notlar = string.IsNullOrWhiteSpace(notlar) ? null : notlar.Trim()
        });

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
    }

    private void KiloDegeriniDuzenle(EvcilHayvan model)
    {
        ModelState.Remove(nameof(EvcilHayvan.Kilo));
        var hamKilo = Request.Form[nameof(EvcilHayvan.Kilo)].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(hamKilo))
        {
            ModelState.AddModelError(nameof(EvcilHayvan.Kilo), "Kilo alanı zorunludur.");
            return;
        }

        var normalize = hamKilo.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalize, NumberStyles.Number, CultureInfo.InvariantCulture, out var kilo))
        {
            ModelState.AddModelError(nameof(EvcilHayvan.Kilo), "Geçerli bir sayı girin (örneğin 6,7 veya 8.5).");
            return;
        }

        if (kilo < 0.05m || kilo > 500m)
        {
            ModelState.AddModelError(nameof(EvcilHayvan.Kilo), "Kilo 0,05 kg ile 500 kg arasında olmalıdır.");
            return;
        }

        model.Kilo = kilo;
    }

    private async Task<string> FotografKaydetAsync(IFormFile dosya)
    {
        var klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(klasorYolu);

        var uzanti = Path.GetExtension(dosya.FileName);
        var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
        var tamYol = Path.Combine(klasorYolu, dosyaAdi);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream);

        return $"/uploads/pets/{dosyaAdi}";
    }
}