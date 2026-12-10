using Microsoft.AspNetCore.Identity;

namespace VeterinerSistemi.Models;

public class ApplicationUser : IdentityUser
{
    public string? AdSoyad { get; set; }
}