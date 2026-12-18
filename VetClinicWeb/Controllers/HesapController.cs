using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinikApp.Controllers.Api;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly SignInManager<Kullanici> _signInManager;
        private readonly IConfiguration _config;

        public HesapController(
            UserManager<Kullanici> userManager,
            SignInManager<Kullanici> signInManager,
            IConfiguration config)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
        }

        [HttpGet]
        public IActionResult Giris()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(string email, string sifre, bool beniHatirla = false)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "E-posta ve şifre alanları zorunludur.";
                return View();
            }

            var sonuc = await _signInManager.PasswordSignInAsync(email.Trim(), sifre, beniHatirla, lockoutOnFailure: false);
            if (sonuc.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Hata = "E-posta veya şifre hatalı.";
            return View();
        }

        [HttpGet]
        public IActionResult Kayit()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(string adSoyad, string email, string sifre)
        {
            if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "Tüm alanları doldurunuz.";
                return View();
            }

            if (sifre.Length < 6)
            {
                ViewBag.Hata = "Şifre en az 6 karakter olmalıdır.";
                return View();
            }

            var temizEmail = email.Trim();
            var yeniKullanici = new Kullanici
            {
                UserName = temizEmail,
                Email = temizEmail,
                AdSoyad = adSoyad.Trim(),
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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Giris));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> McpToken()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null) return RedirectToAction(nameof(Giris));

            var roller = await _userManager.GetRolesAsync(kullanici);
            var (token, bitis) = AuthApiController.TokenOlustur(kullanici, roller, _config);

            ViewBag.Token = token;
            ViewBag.Bitis = bitis.ToLocalTime();
            ViewBag.McpUrl = $"{Request.Scheme}://{Request.Host}/mcp";
            ViewBag.Rol = string.Join(", ", roller);

            return View();
        }

        public IActionResult ErisimEngellendi() => View();
    }
}