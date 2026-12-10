using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers.Api
{
    [Route("api/klinik")]
    [ApiController]
    public class KlinikApiController : ControllerBase
    {
        private readonly VeterinerServisi _veterinerServisi;
        private readonly RandevuServisi _randevuServisi;
        private readonly AsiServisi _asiServisi;

        public KlinikApiController(
            VeterinerServisi veterinerServisi,
            RandevuServisi randevuServisi,
            AsiServisi asiServisi)
        {
            _veterinerServisi = veterinerServisi;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
        }

        // GET: api/klinik/veterinerler
        [HttpGet("veterinerler")]
        public async Task<IActionResult> VeterinerleriGetir()
        {
            var liste = await _veterinerServisi.TumVeterinerleriGetirAsync();
            return Ok(liste);
        }

        // GET: api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-10
        [HttpGet("uygun-saatler")]
        public async Task<IActionResult> UygunSaatleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
        {
            if (hizmetId <= 0)
                return BadRequest("Geçerli bir hizmetId giriniz.");

            var uygunlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Ok(uygunlar);
        }

        // GET: api/klinik/asilar/Pamuk
        [Authorize]
        [HttpGet("asilar/{hayvanAdi}")]
        public async Task<IActionResult> AsiTakvimiGetir(string hayvanAdi)
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var takvim = await _asiServisi.HayvanAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, yetkiliMi);
            if (takvim == null)
                return NotFound("Evcil hayvan bulunamadı veya bu kaydı görüntüleme yetkiniz yok.");

            return Ok(takvim);
        }

        // GET: api/klinik/rapor/ciro
        [Authorize(Roles = "Admin")]
        [HttpGet("rapor/ciro")]
        public async Task<IActionResult> CiroRaporuGetir()
        {
            var rapor = await _randevuServisi.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }
    }
}