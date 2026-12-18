using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers.Api
{
    public class TokenIstegi
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string Sifre { get; set; } = string.Empty;
    }

    [Route("api/auth")]
    [ApiController]
    public class AuthApiController : ControllerBase
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly IConfiguration _config;

        public AuthApiController(UserManager<Kullanici> userManager, IConfiguration config)
        {
            _userManager = userManager;
            _config = config;
        }

        [HttpPost("token")]
        public async Task<IActionResult> Token([FromBody] TokenIstegi istek)
        {
            var kullanici = await _userManager.FindByEmailAsync(istek.Email);
            if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, istek.Sifre))
                return Unauthorized(new { mesaj = "E-posta veya şifre hatalı." });

            var roller = await _userManager.GetRolesAsync(kullanici);
            var (token, bitis) = TokenOlustur(kullanici, roller, _config);

            return Ok(new { token, bitis });
        }

        public static (string Token, DateTime Bitis) TokenOlustur(
            Kullanici kullanici, IList<string> roller, IConfiguration config)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullanici.Id),
                new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? "")
            };
            claims.AddRange(roller.Select(r => new Claim(ClaimTypes.Role, r)));

            var anahtarMetni = config["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key ayarlanmamış.");
            var anahtar = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(anahtarMetni));
            var bitis = DateTime.UtcNow.AddHours(8);

            var tokenHandler = new JsonWebTokenHandler();
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = config["Jwt:Issuer"],
                Audience = config["Jwt:Audience"],
                Subject = new ClaimsIdentity(claims),
                Expires = bitis,
                SigningCredentials = new SigningCredentials(anahtar, SecurityAlgorithms.HmacSha256)
            };

            return (tokenHandler.CreateToken(descriptor), bitis);
        }
    }
}