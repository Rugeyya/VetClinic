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

        // Ödev gereksinimi: Admin -> ogrencinumarasi@sakarya.edu.tr / Şifre: sau
        var adminEmail = "b231210000@sakarya.edu.tr"; // Kendi öğrenci numaranla değiştir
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

        if (!await context.Klinikler.AnyAsync())
        {
            var klinik = new Klinik
            {
                Ad = "Merkez Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();

            var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SureDakika = 30, Ucret = 750, KlinikId = klinik.Id };
            var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Koruyucu aşı ve kayıt", SureDakika = 20, Ucret = 600, KlinikId = klinik.Id };
            context.Hizmetler.AddRange(muayene, asi);
            await context.SaveChangesAsync();

            var vetUserEmail = "vet@sakarya.edu.tr";
            var vetUser = await userManager.FindByEmailAsync(vetUserEmail);
            if (vetUser == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetUserEmail,
                    Email = vetUserEmail,
                    AdSoyad = "Dr. Ayşe Yılmaz",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(vetUser, "Vet123!");
                await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }

            var vet = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Yılmaz",
                UzmanlikAlani = "Küçük Hayvan",
                Ozgecmis = "Kedi ve köpek iç hastalıkları ve koruyucu hekimlik.",
                MusaitlikBaslangic = new TimeSpan(9, 0, 0),
                MusaitlikBitis = new TimeSpan(17, 0, 0),
                KlinikId = klinik.Id,
                ApplicationUserId = vetUser.Id
            };
            context.Veterinerler.Add(vet);
            await context.SaveChangesAsync();

            context.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = muayene.Id },
                new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = asi.Id }
            );
            await context.SaveChangesAsync();
        }
    }
}