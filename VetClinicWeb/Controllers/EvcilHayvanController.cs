using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] IzinliMimeTipleri = { "image/jpeg", "image/png", "image/webp" };
        private const long MaksDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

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
                ? await _context.EvcilHayvanlar.Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync()
                : await _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).OrderBy(h => h.Ad).ToListAsync();

            return View(hayvanlar);
        }

        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");
            if (!yetkiliMi && hayvan.SahipId != KullaniciIdGetir())
                return Forbid();

            return View(hayvan);
        }

        [HttpGet]
        public IActionResult Ekle() => View(new EvcilHayvan { DogumTarihi = DateTime.Today });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan model, IFormFile? fotograf)
        {
            model.SahipId = KullaniciIdGetir();
            ModelState.Remove("SahipId");

            if (model.DogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri bir tarih olamaz.");

            if (!ModelState.IsValid)
                return View(model);

            if (fotograf != null && fotograf.Length > 0)
            {
                var (basarili, yol, hata) = await FotografKaydetAsync(fotograf);
                if (!basarili)
                {
                    ModelState.AddModelError("FotografYolu", hata!);
                    return View(model);
                }
                model.FotografYolu = yol;
            }

            model.Ad = model.Ad.Trim();
            model.Tur = model.Tur.Trim();
            model.Irk = model.Irk?.Trim();

            _context.EvcilHayvanlar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Evcil hayvan başarıyla eklendi.";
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
        public async Task<IActionResult> Duzenle(
            int id,
            EvcilHayvan model,
            IFormFile? fotograf,
            bool fotografiKaldir = false)
        {
            var mevcut = await _context.EvcilHayvanlar.FindAsync(id);
            if (mevcut == null) return NotFound();

            if (!User.IsInRole("Admin") && mevcut.SahipId != KullaniciIdGetir())
                return Forbid();

            ModelState.Remove("SahipId");

            if (model.DogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri bir tarih olamaz.");

            if (!ModelState.IsValid)
            {
                model.FotografYolu = mevcut.FotografYolu;
                return View(model);
            }

            string? eskiYol = mevcut.FotografYolu;
            string? silinecekEskiYol = null;

            if (fotograf != null && fotograf.Length > 0)
            {
                var (basarili, yeniYol, hata) = await FotografKaydetAsync(fotograf);
                if (!basarili)
                {
                    ModelState.AddModelError("FotografYolu", hata!);
                    model.FotografYolu = mevcut.FotografYolu;
                    return View(model);
                }
                mevcut.FotografYolu = yeniYol;
                silinecekEskiYol = eskiYol;
            }
            else if (fotografiKaldir && !string.IsNullOrEmpty(eskiYol))
            {
                mevcut.FotografYolu = null;
                silinecekEskiYol = eskiYol;
            }

            mevcut.Ad = model.Ad.Trim();
            mevcut.Tur = model.Tur.Trim();
            mevcut.Irk = model.Irk?.Trim();
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.Kilo = model.Kilo;

            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(silinecekEskiYol))
                FotografSil(silinecekEskiYol);

            TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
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

            string? eskiYol = hayvan.FotografYolu;
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            FotografSil(eskiYol);

            TempData["Basari"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(bool Basarili, string? Yol, string? Hata)> FotografKaydetAsync(IFormFile fotograf)
        {
            if (fotograf.Length > MaksDosyaBoyutu)
                return (false, null, "Fotoğraf boyutu en fazla 5 MB olabilir.");

            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti) ||
                (!string.IsNullOrWhiteSpace(fotograf.ContentType) &&
                 !IzinliMimeTipleri.Contains(fotograf.ContentType.ToLowerInvariant())))
            {
                return (false, null, "Yalnızca JPG, JPEG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
            }

            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = Guid.NewGuid() + uzanti;
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await fotograf.CopyToAsync(stream);
            }

            return (true, "/uploads/" + dosyaAdi, null);
        }

        private void FotografSil(string? fotografYolu)
        {
            if (string.IsNullOrWhiteSpace(fotografYolu) ||
                !fotografYolu.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                return;

            var dosyaAdi = Path.GetFileName(fotografYolu);
            var tamYol = Path.Combine(_env.WebRootPath, "uploads", dosyaAdi);

            try
            {
                if (System.IO.File.Exists(tamYol))
                    System.IO.File.Delete(tamYol);
            }
            catch
            {
                // Disk temizliği başarısız olursa veritabanı işlemini engelleme
            }
        }
    }
}