using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetKlinikApp.Data;
using VetKlinikApp.Models;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly KlinikDbContext _context;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(KlinikDbContext context, RandevuServisi randevuServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciIdGetir() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var kullaniciId = KullaniciIdGetir();
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (User.IsInRole("Admin"))
            {
                // Admin tüm randevuları görür
            }
            else if (User.IsInRole("Veteriner"))
            {
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
            }

            var liste = await sorgu.OrderByDescending(r => r.TarihSaat).ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> Al()
        {
            var kullaniciId = KullaniciIdGetir();
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(int hayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var kullaniciId = KullaniciIdGetir();
            var sonuc = await _randevuServisi.RandevuOlusturAsync(kullaniciId, hayvanId, veterinerId, hizmetId, tarihSaat);

            if (!sonuc.Basarili)
            {
                ViewBag.Hata = sonuc.Mesaj;
                ViewBag.Hayvanlar = await _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();
                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                ViewBag.Veterinerler = await _context.Veterinerler.ToListAsync();
                return View();
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int id, string durum, string? muayeneNotu)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            if (User.IsInRole("Veteriner") && randevu.Veteriner?.KullaniciId != KullaniciIdGetir())
                return Forbid();

            randevu.Durum = durum;
            if (!string.IsNullOrWhiteSpace(muayeneNotu))
            {
                randevu.MuayeneNotu = muayeneNotu;
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu durumu güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydi model)
        {
            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(model);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Aşı kaydı eklendi.";
            }
            return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.EvcilHayvan?.SahipId != KullaniciIdGetir())
                return Forbid();

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}