using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.Models;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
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
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler.Include(v => v.Hizmetler).ToListAsync();
            ViewBag.CiroRaporu = await _randevuServisi.HizmetCiroRaporuGetirAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikGuncelle(Klinik model)
        {
            var klinik = await _context.Klinikler.FindAsync(model.Id);
            if (klinik != null && ModelState.IsValid)
            {
                klinik.Ad = model.Ad;
                klinik.Adres = model.Adres;
                klinik.TelefonNo = model.TelefonNo;
                klinik.AcilisSaati = model.AcilisSaati;
                klinik.KapanisSaati = model.KapanisSaati;
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Klinik bilgileri güncellendi.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet model)
        {
            var ilkKlinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (ilkKlinik != null && model.KlinikId == 0)
                model.KlinikId = ilkKlinik.Id;

            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(model);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Hizmet eklendi.";
            }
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
            int[] secilenHizmetIds)
        {
            if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
            {
                TempData["Hata"] = "Veteriner şifresi en az 6 karakter olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null) return RedirectToAction(nameof(Index));

            var mesaiBaslangic = baslangicSaati ?? new TimeSpan(9, 0, 0);
            var mesaiBitis = bitisSaati ?? new TimeSpan(17, 0, 0);

            if (mesaiBitis <= mesaiBaslangic)
            {
                TempData["Hata"] = "Mesai bitiş saati başlangıç saatinden büyük olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            // Önceden silinmiş veterinerden kalan sahipsiz kullanıcı varsa temizle
            var mevcutKullanici = await _userManager.FindByEmailAsync(email);
            if (mevcutKullanici != null)
            {
                bool baskaVeterinereBagli = await _context.Veterinerler.AnyAsync(v => v.KullaniciId == mevcutKullanici.Id);
                bool adminMi = await _userManager.IsInRoleAsync(mevcutKullanici, "Admin");

                if (!baskaVeterinereBagli && !adminMi)
                    await _userManager.DeleteAsync(mevcutKullanici);
                else
                {
                    TempData["Hata"] = "Bu e-posta adresi sistemde zaten kayıtlı.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var kullanici = new Kullanici
            {
                UserName = email,
                Email = email,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };

            var sonuc = await _userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                TempData["Hata"] = "Veteriner hesabı oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            await _userManager.AddToRoleAsync(kullanici, "Veteriner");

            var hizmetler = await _context.Hizmetler.Where(h => secilenHizmetIds.Contains(h.Id)).ToListAsync();

            var veteriner = new Veteriner
            {
                AdSoyad = adSoyad,
                UzmanlikAlani = uzmanlikAlani,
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerSil(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet != null)
            {
                var kullaniciId = vet.KullaniciId;

                if (vet.Randevular.Any())
                    _context.Randevular.RemoveRange(vet.Randevular);

                _context.Veterinerler.Remove(vet);
                await _context.SaveChangesAsync();

                // Bağlı Identity hesabını da sil (e-posta tekrar kullanılabilsin)
                if (!string.IsNullOrEmpty(kullaniciId))
                {
                    var kullanici = await _userManager.FindByIdAsync(kullaniciId);
                    if (kullanici != null && !await _userManager.IsInRoleAsync(kullanici, "Admin"))
                        await _userManager.DeleteAsync(kullanici);
                }

                TempData["Basari"] = "Veteriner hekim ve giriş hesabı silindi.";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}