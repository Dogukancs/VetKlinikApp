using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.DTO;
using VetKlinikApp.Models;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private static readonly DayOfWeek[] HaftaGunleri =
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        };

        private readonly KlinikDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly RandevuServisi _randevuServisi;

        public AdminController(
            KlinikDbContext context,
            UserManager<Kullanici> userManager,
            RandevuServisi randevuServisi)
        {
            _context = context;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            ViewBag.CiroRaporu = await _randevuServisi.HizmetCiroRaporuGetirAsync();
            ViewBag.OzetRapor = await _randevuServisi.OzetRaporGetirAsync();
            ViewBag.HekimPerformans = await _randevuServisi.HekimPerformansRaporuGetirAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikGuncelle(Klinik model)
        {
            var klinik = await _context.Klinikler.FindAsync(model.Id);
            if (klinik == null) return NotFound();

            if (!ModelState.IsValid)
            {
                TempData["Hata"] = ModelHatalariniGetir();
                return RedirectToAction(nameof(Index));
            }

            if (model.KapanisSaati <= model.AcilisSaati)
            {
                TempData["Hata"] = "Kapanış saati açılış saatinden büyük olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            klinik.Ad = model.Ad.Trim();
            klinik.Adres = model.Adres.Trim();
            klinik.TelefonNo = model.TelefonNo?.Trim();
            klinik.AcilisSaati = model.AcilisSaati;
            klinik.KapanisSaati = model.KapanisSaati;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet model)
        {
            var ilkKlinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (ilkKlinik == null)
            {
                TempData["Hata"] = "Önce klinik tanımı oluşturulmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            if (model.KlinikId == 0)
                model.KlinikId = ilkKlinik.Id;

            if (!ModelState.IsValid)
            {
                TempData["Hata"] = ModelHatalariniGetir();
                return RedirectToAction(nameof(Index));
            }

            model.Ad = model.Ad.Trim();
            model.Aciklama = model.Aciklama?.Trim();
            _context.Hizmetler.Add(model);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetGuncelle(Hizmet model)
        {
            var hizmet = await _context.Hizmetler.FindAsync(model.Id);
            if (hizmet == null) return NotFound();

            if (!ModelState.IsValid)
            {
                TempData["Hata"] = ModelHatalariniGetir();
                return RedirectToAction(nameof(Index));
            }

            hizmet.Ad = model.Ad.Trim();
            hizmet.Aciklama = model.Aciklama?.Trim();
            hizmet.SureDakika = model.SureDakika;
            hizmet.Ucret = model.Ucret;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(
            string adSoyad,
            string uzmanlikAlani,
            string email,
            string sifre,
            TimeSpan? baslangicSaati,
            TimeSpan? bitisSaati,
            int[]? secilenHizmetIds)
        {
            if (string.IsNullOrWhiteSpace(adSoyad) ||
                string.IsNullOrWhiteSpace(uzmanlikAlani) ||
                string.IsNullOrWhiteSpace(email))
            {
                TempData["Hata"] = "Ad soyad, uzmanlık alanı ve e-posta alanları zorunludur.";
                return RedirectToAction(nameof(Index));
            }

            var temizEmail = email.Trim();
            if (!new EmailAddressAttribute().IsValid(temizEmail))
            {
                TempData["Hata"] = "Geçerli bir e-posta adresi giriniz.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
            {
                TempData["Hata"] = "Veteriner şifresi en az 6 karakter olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                TempData["Hata"] = "Önce klinik tanımı oluşturulmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            var mesaiBaslangic = baslangicSaati ?? new TimeSpan(9, 0, 0);
            var mesaiBitis = bitisSaati ?? new TimeSpan(17, 0, 0);

            if (mesaiBitis <= mesaiBaslangic)
            {
                TempData["Hata"] = "Mesai bitiş saati başlangıç saatinden büyük olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            // Önceden silinmiş veterinerden kalan sahipsiz kullanıcı varsa temizle
            var mevcutKullanici = await _userManager.FindByEmailAsync(temizEmail);
            if (mevcutKullanici != null)
            {
                bool baskaVeterinereBagli = await _context.Veterinerler.AnyAsync(v => v.KullaniciId == mevcutKullanici.Id);
                bool adminMi = await _userManager.IsInRoleAsync(mevcutKullanici, "Admin");
                bool uyeMi = await _userManager.IsInRoleAsync(mevcutKullanici, "Uye");
                bool hayvaniVarMi = await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == mevcutKullanici.Id);

                if (!baskaVeterinereBagli && !adminMi && !uyeMi && !hayvaniVarMi)
                {
                    await _userManager.DeleteAsync(mevcutKullanici);
                }
                else
                {
                    TempData["Hata"] = "Bu e-posta adresi sistemde başka bir kullanıcı tarafından kullanılıyor.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var temizAd = adSoyad.Trim();
            var kullanici = new Kullanici
            {
                UserName = temizEmail,
                Email = temizEmail,
                AdSoyad = temizAd,
                EmailConfirmed = true
            };

            var sonuc = await _userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                TempData["Hata"] = "Veteriner hesabı oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            await _userManager.AddToRoleAsync(kullanici, "Veteriner");

            var secilenler = secilenHizmetIds ?? Array.Empty<int>();
            var hizmetler = await _context.Hizmetler
                .Where(h => secilenler.Contains(h.Id))
                .ToListAsync();

            var veteriner = new Veteriner
            {
                AdSoyad = temizAd,
                UzmanlikAlani = uzmanlikAlani.Trim(),
                KullaniciId = kullanici.Id,
                KlinikId = klinik.Id,
                Hizmetler = hizmetler
            };

            for (int i = 1; i <= 5; i++)
            {
                veteriner.CalismaSaatleri.Add(new CalismaSaati
                {
                    Gun = (DayOfWeek)i,
                    BaslangicSaati = mesaiBaslangic,
                    BitisSaati = mesaiBitis
                });
            }

            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Veteriner hekim başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var mesailer = HaftaGunleri.Select(gun =>
            {
                var kayit = vet.CalismaSaatleri.FirstOrDefault(c => c.Gun == gun);
                return new MesaiGirdisi
                {
                    Gun = gun,
                    Aktif = kayit != null,
                    Baslangic = kayit?.BaslangicSaati ?? new TimeSpan(9, 0, 0),
                    Bitis = kayit?.BitisSaati ?? new TimeSpan(17, 0, 0)
                };
            }).ToList();

            ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Mesailer = mesailer;
            return View(vet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDuzenle(
            int id,
            string adSoyad,
            string uzmanlikAlani,
            int[]? secilenHizmetIds,
            List<MesaiGirdisi>? mesailer)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var mesaiListesi = mesailer ?? new List<MesaiGirdisi>();

            if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(uzmanlikAlani))
            {
                ViewBag.Hata = "Ad soyad ve uzmanlık alanı zorunludur.";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                ViewBag.Mesailer = mesaiListesi;
                return View(vet);
            }

            if (adSoyad.Trim().Length > 100 || uzmanlikAlani.Trim().Length > 100)
            {
                ViewBag.Hata = "Ad soyad ve uzmanlık alanı en fazla 100 karakter olabilir.";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                ViewBag.Mesailer = mesaiListesi;
                return View(vet);
            }

            var aktifMesailer = mesaiListesi.Where(m => m.Aktif).ToList();
            if (aktifMesailer.Any(m => m.Bitis <= m.Baslangic))
            {
                ViewBag.Hata = "Aktif seçilen her gün için bitiş saati başlangıç saatinden büyük olmalıdır.";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                ViewBag.Mesailer = mesaiListesi;
                return View(vet);
            }

            vet.AdSoyad = adSoyad.Trim();
            vet.UzmanlikAlani = uzmanlikAlani.Trim();

            var secilenler = secilenHizmetIds ?? Array.Empty<int>();
            var yeniHizmetler = await _context.Hizmetler
                .Where(h => secilenler.Contains(h.Id))
                .ToListAsync();

            vet.Hizmetler.Clear();
            vet.Hizmetler.AddRange(yeniHizmetler);

            _context.CalismaSaatleri.RemoveRange(vet.CalismaSaatleri.ToList());
            foreach (var m in aktifMesailer)
            {
                _context.CalismaSaatleri.Add(new CalismaSaati
                {
                    VeterinerId = vet.Id,
                    Gun = m.Gun,
                    BaslangicSaati = m.Baslangic,
                    BitisSaati = m.Bitis
                });
            }

            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(vet.KullaniciId))
            {
                var kullanici = await _userManager.FindByIdAsync(vet.KullaniciId);
                if (kullanici != null && kullanici.AdSoyad != vet.AdSoyad)
                {
                    kullanici.AdSoyad = vet.AdSoyad;
                    await _userManager.UpdateAsync(kullanici);
                }
            }

            TempData["Basari"] = "Veteriner bilgileri, hizmetler ve çalışma saatleri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerSil(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Randevular)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            if (vet.Randevular.Any())
            {
                TempData["Hata"] = "Bu veteriner hekime ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var kullaniciId = vet.KullaniciId;
            vet.Hizmetler.Clear();
            _context.Veterinerler.Remove(vet);
            await _context.SaveChangesAsync();

            // Bağlı Identity hesabını da sil (e-posta tekrar kullanılabilsin)
            if (!string.IsNullOrEmpty(kullaniciId))
            {
                var kullanici = await _userManager.FindByIdAsync(kullaniciId);
                if (kullanici != null &&
                    !await _userManager.IsInRoleAsync(kullanici, "Admin") &&
                    !await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == kullaniciId))
                {
                    await _userManager.DeleteAsync(kullanici);
                }
            }

            TempData["Basari"] = "Veteriner hekim ve giriş hesabı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private string ModelHatalariniGetir()
        {
            var hatalar = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m));

            return string.Join(" ", hatalar);
        }
    }
}