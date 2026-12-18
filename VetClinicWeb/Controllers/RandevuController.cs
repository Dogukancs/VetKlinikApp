using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.Models;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private static readonly string[] GecerliDurumlar =
            { "Bekliyor", "Onaylandi", "Reddedildi", "Tamamlandi" };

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
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(int hayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var kullaniciId = KullaniciIdGetir();

            if (tarihSaat == default)
            {
                ViewBag.Hata = "Lütfen uygun bir randevu tarihi ve saati seçiniz.";
                await AlViewHazirlaAsync(kullaniciId, hayvanId, hizmetId, DateTime.Today.AddDays(1));
                return View();
            }

            var sonuc = await _randevuServisi.RandevuOlusturAsync(kullaniciId, hayvanId, veterinerId, hizmetId, tarihSaat);

            if (!sonuc.Basarili)
            {
                ViewBag.Hata = sonuc.Mesaj;
                await AlViewHazirlaAsync(kullaniciId, hayvanId, hizmetId, tarihSaat);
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

            if (string.IsNullOrWhiteSpace(durum) || !GecerliDurumlar.Contains(durum.Trim()))
            {
                TempData["Hata"] = "Geçersiz randevu durumu.";
                return RedirectToAction(nameof(Index));
            }

            if (muayeneNotu != null && muayeneNotu.Trim().Length > 500)
            {
                TempData["Hata"] = "Muayene notu en fazla 500 karakter olabilir.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = durum.Trim();
            if (!string.IsNullOrWhiteSpace(muayeneNotu))
            {
                randevu.MuayeneNotu = muayeneNotu.Trim();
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
            if (!await _context.EvcilHayvanlar.AnyAsync(h => h.Id == model.EvcilHayvanId))
                return NotFound();

            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
            {
                TempData["Hata"] = "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.";
                return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
            }

            if (!ModelState.IsValid)
            {
                var hatalar = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                TempData["Hata"] = string.Join(" ", hatalar);
                return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
            }

            model.AsiAdi = model.AsiAdi.Trim();
            model.Notlar = model.Notlar?.Trim();
            _context.AsiKayitlari.Add(model);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı eklendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> AsiDuzenle(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            return View(asi);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(int id, AsiKaydi model)
        {
            var mevcut = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (mevcut == null) return NotFound();

            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.");

            if (!ModelState.IsValid)
            {
                model.EvcilHayvan = mevcut.EvcilHayvan;
                model.EvcilHayvanId = mevcut.EvcilHayvanId;
                return View(model);
            }

            mevcut.AsiAdi = model.AsiAdi.Trim();
            mevcut.YapildigiTarih = model.YapildigiTarih;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
            mevcut.Notlar = model.Notlar?.Trim();
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return NotFound();

            int hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı silindi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            bool adminMi = User.IsInRole("Admin");
            if (!adminMi && randevu.EvcilHayvan?.SahipId != KullaniciIdGetir())
                return Forbid();

            if (!adminMi && randevu.Durum != "Bekliyor")
            {
                TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular iptal edilebilir.";
                return RedirectToAction(nameof(Index));
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();

            TempData["Basari"] = adminMi ? "Randevu silindi." : "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task AlViewHazirlaAsync(string kullaniciId, int hayvanId, int hizmetId, DateTime tarih)
        {
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.SeciliHayvanId = hayvanId;
            ViewBag.SeciliHizmetId = hizmetId;
            ViewBag.SeciliTarih = tarih.ToString("yyyy-MM-dd");
        }
    }
}