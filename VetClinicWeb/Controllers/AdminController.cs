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
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(string adSoyad, string uzmanlikAlani, string email, string sifre, int[] secilenHizmetIds)
        {
            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null) return RedirectToAction(nameof(Index));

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
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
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
            var vet = await _context.Veterinerler.FindAsync(id);
            if (vet != null)
            {
                _context.Veterinerler.Remove(vet);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}