using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicWeb.Entities;
using VetClinicWeb.Models;

namespace VetClinicWeb.Data
{
    public static class VeriBaslatici
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<KlinikDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<Kullanici>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Bekleyen migration varsa otomatik uygula
            await context.Database.MigrateAsync();

            // 1. Rolleri oluştur
            string[] roles = { "Admin", "Veteriner", "Uye" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Zorunlu Admin kullanıcısını oluştur
            const string adminEmail = "g221210386@sakarya.edu.tr";
            const string adminPassword = "sau";

            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new Kullanici
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // 3. Örnek Klinik ve Hizmetler (Veritabanı boşsa ekle)
            if (!await context.Clinics.AnyAsync())
            {
                var clinic = new Klinik
                {
                    Name = "Sakarya Merkez Veteriner Kliniği",
                    Address = "Serdivan, Sakarya",
                    Phone = "0264 555 00 00",
                    OpenTime = new TimeSpan(9, 0, 0),
                    CloseTime = new TimeSpan(19, 0, 0)
                };

                context.Clinics.Add(clinic);
                await context.SaveChangesAsync();

                var services = new List<Hizmet>
                {
                    new Hizmet
                    {
                        ClinicId = clinic.Id,
                        Name = "Genel Muayene",
                        Description = "Kapsamlı fiziksel muayene ve sağlık kontrolü",
                        DurationMinutes = 30,
                        Price = 600
                    },
                    new Hizmet
                    {
                        ClinicId = clinic.Id,
                        Name = "Aşı Uygulaması",
                        Description = "Karma, kuduz ve iç-dış parazit aşı uygulamaları",
                        DurationMinutes = 20,
                        Price = 450
                    },
                    new Hizmet
                    {
                        ClinicId = clinic.Id,
                        Name = "Diş Temizliği ve Bakımı",
                        Description = "Ultrasonik diş taşı temizliği ve ağız sağlığı bakımı",
                        DurationMinutes = 45,
                        Price = 1200
                    },
                    new Hizmet
                    {
                        ClinicId = clinic.Id,
                        Name = "Kısırlaştırma Operasyonu",
                        Description = "Operasyon öncesi kontrol ve cerrahi kısırlaştırma işlemi",
                        DurationMinutes = 90,
                        Price = 3500
                    }
                };

                context.Services.AddRange(services);
                await context.SaveChangesAsync();
            }
        }
    }
}