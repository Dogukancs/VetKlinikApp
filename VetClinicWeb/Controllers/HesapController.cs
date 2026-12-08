using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly SignInManager<Kullanici> _signInManager;

        public HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Giris() => View();

        [HttpPost]
        public async Task<IActionResult> Giris(string email, string sifre, bool beniHatirla = false)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "E-posta ve şifre alanları zorunludur.";
                return View();
            }

            var sonuc = await _signInManager.PasswordSignInAsync(email, sifre, beniHatirla, lockoutOnFailure: false);
            if (sonuc.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Hata = "E-posta veya şifre hatalı.";
            return View();
        }

        [HttpGet]
        public IActionResult Kayit() => View();

        [HttpPost]
        public async Task<IActionResult> Kayit(string adSoyad, string email, string sifre)
        {
            if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "Tüm alanları doldurunuz.";
                return View();
            }

            var yeniKullanici = new Kullanici
            {
                UserName = email,
                Email = email,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };

            var sonuc = await _userManager.CreateAsync(yeniKullanici, sifre);
            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(yeniKullanici, "Uye");
                await _signInManager.SignInAsync(yeniKullanici, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Hata = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult ErisimEngellendi() => View();
    }
}