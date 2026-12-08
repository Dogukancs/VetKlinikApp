using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetKlinikApp.Data;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly KlinikDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(KlinikDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string KullaniciIdGetir() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var kullaniciId = KullaniciIdGetir();
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var hayvanlar = yetkiliMi
                ? await _context.EvcilHayvanlar.Include(h => h.Sahip).ToListAsync()
                : await _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();

            return View(hayvanlar);
        }

        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");
            if (!yetkiliMi && hayvan.SahipId != KullaniciIdGetir())
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpGet]
        public IActionResult Ekle() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan model, IFormFile? fotograf)
        {
            model.SahipId = KullaniciIdGetir();
            ModelState.Remove("SahipId");

            if (!ModelState.IsValid)
                return View(model);

            if (fotograf != null && fotograf.Length > 0)
            {
                string klasor = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(klasor);
                string dosyaAdi = Guid.NewGuid() + Path.GetExtension(fotograf.FileName);
                string tamYol = Path.Combine(klasor, dosyaAdi);

                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                    await fotograf.CopyToAsync(stream);
                }
                model.FotografYolu = "/uploads/" + dosyaAdi;
            }

            _context.EvcilHayvanlar.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole("Admin") && hayvan.SahipId != KullaniciIdGetir())
                return Forbid();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan model)
        {
            var mevcut = await _context.EvcilHayvanlar.FindAsync(id);
            if (mevcut == null) return NotFound();

            if (!User.IsInRole("Admin") && mevcut.SahipId != KullaniciIdGetir())
                return Forbid();

            ModelState.Remove("SahipId");
            if (!ModelState.IsValid)
                return View(model);

            mevcut.Ad = model.Ad;
            mevcut.Tur = model.Tur;
            mevcut.Irk = model.Irk;
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.Kilo = model.Kilo;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            if (!User.IsInRole("Admin") && hayvan.SahipId != KullaniciIdGetir())
                return Forbid();

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}