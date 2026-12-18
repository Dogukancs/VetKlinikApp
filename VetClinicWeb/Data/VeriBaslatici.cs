using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Models;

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
                    Ad = "Sakarya Veteriner Kliniği",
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

            // 4. Hizmet ve Hekim Çeşitliliğini Zenginleştir (Mevcut DB'de de çalışır)
            var mevcutKlinik = await context.Klinikler.FirstOrDefaultAsync();
            if (mevcutKlinik != null)
            {
                await HizmetVeHekimVerileriniZenginlestirAsync(context, userManager, mevcutKlinik);
            }
        }

        private static async Task HizmetVeHekimVerileriniZenginlestirAsync(
            KlinikDbContext context,
            UserManager<Kullanici> userManager,
            Klinik klinik)
        {
            var ornekHizmetler = new List<(string Ad, string Aciklama, string EskiAciklama, int Sure, decimal Ucret)>
            {
                ("Genel Muayene", "Detaylı fiziksel muayene, ateş ölçümü ve genel sağlık değerlendirmesi", "Detaylı fiziksel kontrol", 30, 850m),
                ("Aşı Uygulaması", "Karma, kuduz, lösemi ve mevsimsel koruyucu aşı uygulamaları", "Karma ve kuduz aşıları", 20, 950m),
                ("İç ve Dış Parazit Uygulaması", "Kedi ve köpekler için koruyucu parazit damla ve tablet uygulamaları", "", 15, 550m),
                ("Mikroçip ve Pasaport Kaydı", "Kimliklendirme mikroçipi uygulaması ve sağlık karnesi işlemleri", "", 20, 650m),
                ("Kan Tahlili ve Laboratuvar", "Hemogram, biyokimya ve hızlı tanı testleri", "", 25, 1250m),
                ("Röntgen ve Ultrason Görüntüleme", "Dijital radyografi ve yumuşak doku ultrason kontrolü", "", 30, 1450m),
                ("Diş Temizliği", "Ultrasonik tartar temizliği, polisaj ve ağız içi kontrol", "Tartar temizliği ve bakım", 45, 2400m),
                ("Yara Bakımı ve Pansuman", "Yüzeyel yaralanma temizliği, dikiş kontrolü ve bandaj değişimi", "", 25, 650m),
                ("Cerrahi Ön Muayene ve Kısırlaştırma", "Anestezi öncesi değerlendirme ve rutin yumuşak doku operasyonları", "", 60, 4200m)
            };

            var mevcutHizmetler = await context.Hizmetler.ToListAsync();

            foreach (var item in ornekHizmetler)
            {
                var kayit = mevcutHizmetler.FirstOrDefault(h => h.Ad == item.Ad);
                if (kayit == null)
                {
                    context.Hizmetler.Add(new Hizmet
                    {
                        Ad = item.Ad,
                        Aciklama = item.Aciklama,
                        SureDakika = item.Sure,
                        Ucret = item.Ucret,
                        KlinikId = klinik.Id
                    });
                }
                else if (!string.IsNullOrEmpty(item.EskiAciklama) && kayit.Aciklama == item.EskiAciklama)
                {
                    // Eski varsayılan kayıtları Admin henüz değiştirmediyse güncelle
                    kayit.Aciklama = item.Aciklama;
                    kayit.SureDakika = item.Sure;
                    kayit.Ucret = item.Ucret;
                }
            }
            await context.SaveChangesAsync();

            var tumHizmetler = await context.Hizmetler.ToListAsync();

            // Mevcut Ahmet Yılmaz hekimine eksik kalan ilgili hizmetleri ekle
            var ahmet = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.AdSoyad.Contains("Ahmet Yılmaz"));

            if (ahmet != null)
            {
                string[] ahmetHizmetleri =
                {
                    "İç ve Dış Parazit Uygulaması",
                    "Mikroçip ve Pasaport Kaydı",
                    "Kan Tahlili ve Laboratuvar"
                };

                foreach (var ad in ahmetHizmetleri)
                {
                    var h = tumHizmetler.FirstOrDefault(x => x.Ad == ad);
                    if (h != null && !ahmet.Hizmetler.Any(x => x.Id == h.Id))
                        ahmet.Hizmetler.Add(h);
                }
            }

            // Yeni uzman hekimler (Cumartesi mesaisi dahil, şifre: sau)
            var yeniHekimler = new List<(string AdSoyad, string Uzmanlik, string Email, string[] Hizmetler, DayOfWeek[] Gunler, TimeSpan Bas, TimeSpan Bit)>
            {
                (
                    "Vet. Hek. Zeynep Kaya",
                    "Cerrahi & Ortopedi",
                    "zeynep.kaya@sakarya.edu.tr",
                    new[] { "Genel Muayene", "Yara Bakımı ve Pansuman", "Röntgen ve Ultrason Görüntüleme", "Cerrahi Ön Muayene ve Kısırlaştırma" },
                    new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                    new TimeSpan(10, 0, 0),
                    new TimeSpan(18, 0, 0)
                ),
                (
                    "Vet. Hek. Mert Demir",
                    "Ağız, Diş Sağlığı & Koruyucu Hekimlik",
                    "mert.demir@sakarya.edu.tr",
                    new[] { "Genel Muayene", "Aşı Uygulaması", "Diş Temizliği", "İç ve Dış Parazit Uygulaması", "Mikroçip ve Pasaport Kaydı" },
                    new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
                    new TimeSpan(9, 0, 0),
                    new TimeSpan(17, 0, 0)
                ),
                (
                    "Vet. Hek. Elif Şahin",
                    "Laboratuvar, Görüntüleme & İç Hastalıkları",
                    "elif.sahin@sakarya.edu.tr",
                    new[] { "Genel Muayene", "Aşı Uygulaması", "Kan Tahlili ve Laboratuvar", "Röntgen ve Ultrason Görüntüleme", "İç ve Dış Parazit Uygulaması" },
                    new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                    new TimeSpan(9, 0, 0),
                    new TimeSpan(17, 0, 0)
                )
            };

            foreach (var v in yeniHekimler)
            {
                var kullanici = await userManager.FindByEmailAsync(v.Email);
                if (kullanici == null)
                {
                    kullanici = new Kullanici
                    {
                        UserName = v.Email,
                        Email = v.Email,
                        AdSoyad = v.AdSoyad,
                        EmailConfirmed = true
                    };

                    var sonuc = await userManager.CreateAsync(kullanici, "sau");
                    if (!sonuc.Succeeded) continue;
                    await userManager.AddToRoleAsync(kullanici, "Veteriner");
                }

                if (!await context.Veterinerler.AnyAsync(x => x.KullaniciId == kullanici.Id))
                {
                    var hekim = new Veteriner
                    {
                        AdSoyad = v.AdSoyad,
                        UzmanlikAlani = v.Uzmanlik,
                        KullaniciId = kullanici.Id,
                        KlinikId = klinik.Id,
                        Hizmetler = tumHizmetler.Where(h => v.Hizmetler.Contains(h.Ad)).ToList()
                    };

                    foreach (var gun in v.Gunler)
                    {
                        hekim.CalismaSaatleri.Add(new CalismaSaati
                        {
                            Gun = gun,
                            BaslangicSaati = v.Bas,
                            BitisSaati = v.Bit
                        });
                    }

                    context.Veterinerler.Add(hekim);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}