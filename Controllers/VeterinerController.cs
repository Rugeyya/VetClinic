using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Data;
using VeterinerSistemi.Models;
using VeterinerSistemi.Services;

namespace VeterinerSistemi.Controllers;

[Authorize(Roles = "Veteriner,Admin")]
public class VeterinerController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRandevuService _randevuService;

    public VeterinerController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        IRandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Randevularim()
    {
        var userId = _userManager.GetUserId(User);
        var adminMi = User.IsInRole("Admin");

        var query = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (!adminMi)
        {
            var vet = await _context.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.ApplicationUserId == userId);
            if (vet == null)
                return View(new List<Randevu>());

            query = query.Where(r => r.VeterinerId == vet.Id);
        }

        var liste = await query.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return View(liste);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuDurumGuncelle(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu)
    {
        var sonuc = await _randevuService.DurumGuncelleAsync(randevuId, yeniDurum, muayeneNotu);
        if (!sonuc.Basarili)
            TempData["Hata"] = sonuc.HataMesaji;
        else
            TempData["Basari"] = "Randevu bilgisi güncellendi.";

        return RedirectToAction(nameof(Randevularim));
    }
}