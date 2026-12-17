using Microsoft.AspNetCore.Identity;
using VetKlinikApp.Models;
using Microsoft.EntityFrameworkCore;
namespace VetKlinikApp.Data
{
    public static class VeriBaslatici
    {
        public static async Task BaslatAsync(IServiceProvider servisSaglayici)
        {
            var context = servisSaglayici.GetRequiredService<KlinikDbContext>();
            var userManager = servisSaglayici.GetRequiredService<UserManager<Kullanici>>();
            var roleManager = servisSaglayici.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // 1. Roller
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            // 2. Admin Kullanıcısı (ogrencinumarasi@sakarya.edu.tr / sau)
            string adminEmail = "G221210386@sakarya.edu.tr";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new Kullanici
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(admin, "sau");
                await userManager.AddToRoleAsync(admin, "Admin");
            }

            // 3. Örnek Klinik, Hizmetler, Veteriner ve Üye
            if (!context.Klinikler.Any())
            {
                var klinik = new Klinik
                {
                    Ad = "Sakarya Pati Veteriner Kliniği",
                    Adres = "Serdivan / Sakarya",
                    TelefonNo = "0264 000 00 00",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();

                var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id };
                var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma ve kuduz aşıları", SureDakika = 20, Ucret = 400, KlinikId = klinik.Id };
                var dis = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Tartar temizliği ve bakım", SureDakika = 45, Ucret = 900, KlinikId = klinik.Id };
                context.Hizmetler.AddRange(muayene, asi, dis);
                await context.SaveChangesAsync();

                // Örnek Veteriner Hesabı
                var vetKullanici = new Kullanici
                {
                    UserName = "veteriner@sakarya.edu.tr",
                    Email = "veteriner@sakarya.edu.tr",
                    AdSoyad = "Vet. Hek. Ahmet Yılmaz",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(vetKullanici, "sau");
                await userManager.AddToRoleAsync(vetKullanici, "Veteriner");

                var veteriner = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Ahmet Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan & Dahiliye",
                    KullaniciId = vetKullanici.Id,
                    KlinikId = klinik.Id,
                    Hizmetler = new List<Hizmet> { muayene, asi, dis }
                };

                for (int i = 1; i <= 5; i++)
                {
                    veteriner.CalismaSaatleri.Add(new CalismaSaati
                    {
                        Gun = (DayOfWeek)i,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(17, 0, 0)
                    });
                }
                context.Veterinerler.Add(veteriner);

                // Örnek Üye ve Evcil Hayvan (Pamuk)
                var uye = new Kullanici
                {
                    UserName = "uye@sakarya.edu.tr",
                    Email = "uye@sakarya.edu.tr",
                    AdSoyad = "Ayşe Kaya",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(uye, "sau");
                await userManager.AddToRoleAsync(uye, "Uye");

                var pamuk = new EvcilHayvan
                {
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateTime(2024, 5, 10),
                    Kilo = 4.2,
                    SahipId = uye.Id,
                    AsiKayitlari = new List<AsiKaydi>
                    {
                        new AsiKaydi
                        {
                            AsiAdi = "İç-Dış Parazit",
                            YapildigiTarih = DateTime.Today.AddMonths(-2),
                            SonrakiDozTarihi = DateTime.Today.AddDays(15),
                            Notlar = "Sorunsuz uygulandı."
                        },
                        new AsiKaydi
                        {
                            AsiAdi = "Karma Aşı",
                            YapildigiTarih = DateTime.Today.AddMonths(-6),
                            SonrakiDozTarihi = DateTime.Today.AddMonths(6)
                        }
                    }
                };
                context.EvcilHayvanlar.Add(pamuk);
                await context.SaveChangesAsync();
            }
        }
    }
}