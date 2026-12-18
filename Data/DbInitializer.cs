using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerSistemi.Models;

namespace VeterinerSistemi.Data;

public static class DbInitializer
{
    public static readonly string[] Roller = ["Admin", "Veteriner", "Üye"];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        foreach (var rol in Roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        const string adminEmail = "g231210555@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Sistem Yöneticisi",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        var klinik = await context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            klinik = new Klinik
            {
                Ad = "Merkez Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();
        }

        var muayene = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene" && h.KlinikId == klinik.Id);
        if (muayene == null)
        {
            muayene = new Hizmet
            {
                Ad = "Genel Muayene",
                Aciklama = "Detaylı fiziksel kontrol",
                SureDakika = 30,
                Ucret = 750,
                KlinikId = klinik.Id
            };
            context.Hizmetler.Add(muayene);
        }

        var asi = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Aşı Uygulaması" && h.KlinikId == klinik.Id);
        if (asi == null)
        {
            asi = new Hizmet
            {
                Ad = "Aşı Uygulaması",
                Aciklama = "Koruyucu aşı ve kayıt",
                SureDakika = 20,
                Ucret = 600,
                KlinikId = klinik.Id
            };
            context.Hizmetler.Add(asi);
        }

        await context.SaveChangesAsync();

        // 1. Hekim: Dr. Ayşe Yılmaz
        const string vet1Email = "vet@sakarya.edu.tr";
        var vet1User = await userManager.FindByEmailAsync(vet1Email);
        if (vet1User == null)
        {
            vet1User = new ApplicationUser
            {
                UserName = vet1Email,
                Email = vet1Email,
                AdSoyad = "Dr. Ayşe Yılmaz",
                EmailConfirmed = true
            };

            var vet1Result = await userManager.CreateAsync(vet1User, "Vet123!");
            if (vet1Result.Succeeded)
            {
                await userManager.AddToRoleAsync(vet1User, "Veteriner");
            }
        }

        if (vet1User != null)
        {
            var vet1 = await context.Veterinerler.FirstOrDefaultAsync(v => v.ApplicationUserId == vet1User.Id);
            if (vet1 == null)
            {
                vet1 = new Veteriner
                {
                    AdSoyad = "Dr. Ayşe Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan",
                    Ozgecmis = "Kedi ve köpek iç hastalıkları ve koruyucu hekimlik.",
                    MusaitlikBaslangic = new TimeSpan(9, 0, 0),
                    MusaitlikBitis = new TimeSpan(17, 0, 0),
                    KlinikId = klinik.Id,
                    ApplicationUserId = vet1User.Id
                };
                context.Veterinerler.Add(vet1);
                await context.SaveChangesAsync();
            }

            await HekimHizmetleriniEkleAsync(context, vet1.Id, muayene.Id, asi.Id);
        }
 // 2. Hekim: Dr. Mehmet Kaya
 const string vet2Email = "vet2@sakarya.edu.tr";
 var vet2User = await userManager.FindByEmailAsync(vet2Email);
 if (vet2User == null)
 {
    vet2User = new ApplicationUser
    {
        UserName = vet2Email,
        Email = vet2Email,
        AdSoyad = "Dr. Mehmet Kaya",
        EmailConfirmed = true
    };

    var vet2Result = await userManager.CreateAsync(vet2User, "Vet123!");
    if (vet2Result.Succeeded)
    {
        await userManager.AddToRoleAsync(vet2User, "Veteriner");
    }
 }

 if (vet2User != null)
 {
    var vet2 = await context.Veterinerler.FirstOrDefaultAsync(v => v.ApplicationUserId == vet2User.Id);
    if (vet2 == null)
    {
        vet2 = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Kaya",
            UzmanlikAlani = "Cerrahi ve Ortopedi",
            Ozgecmis = "Yumuşak doku cerrahisi, diş sağlığı ve travma müdahaleleri.",
            MusaitlikBaslangic = new TimeSpan(10, 0, 0),
            MusaitlikBitis = new TimeSpan(18, 0, 0),
            KlinikId = klinik.Id,
            ApplicationUserId = vet2User.Id
        };
        context.Veterinerler.Add(vet2);
        await context.SaveChangesAsync();
    }

    await HekimHizmetleriniEkleAsync(context, vet2.Id, muayene.Id);
 }
}

    private static async Task HekimHizmetleriniEkleAsync(AppDbContext context, int veterinerId, params int[] hizmetIdler)
    {
        var eklenecekler = new List<VeterinerHizmet>();

        foreach (var hizmetId in hizmetIdler.Distinct())
        {
            var varMi = await context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!varMi)
            {
                eklenecekler.Add(new VeterinerHizmet
                {
                    VeterinerId = veterinerId,
                    HizmetId = hizmetId
                });
            }
        }

        if (eklenecekler.Count > 0)
        {
            context.VeterinerHizmetler.AddRange(eklenecekler);
            await context.SaveChangesAsync();
        }
    }
}