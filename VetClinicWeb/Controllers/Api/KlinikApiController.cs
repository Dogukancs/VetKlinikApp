using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinikApp.DTO;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers.Api
{
    [Route("api/klinik")]
    [ApiController]
    public class KlinikApiController : ControllerBase
    {
        private static readonly string[] GecerliDurumlar =
            { "Bekliyor", "Onaylandi", "Reddedildi", "Tamamlandi" };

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

        // GET: api/klinik/hizmetler
        [HttpGet("hizmetler")]
        public async Task<IActionResult> HizmetleriGetir()
        {
            var liste = await _randevuServisi.HizmetleriGetirAsync();
            return Ok(liste);
        }

        // GET: api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-20
        [HttpGet("uygun-saatler")]
        public async Task<IActionResult> UygunSaatleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId giriniz." });

            if (!tarih.HasValue)
                return BadRequest(new { mesaj = "Geçerli bir tarih giriniz (YYYY-AA-GG)." });

            if (!await _randevuServisi.HizmetVarMiAsync(hizmetId))
                return NotFound(new { mesaj = "Seçilen hizmet bulunamadı." });

            var uygunlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            return Ok(uygunlar);
        }

        // GET: api/klinik/asilar/yaklasan?gun=30
        [Authorize(Policy = "ApiYetki")]
        [HttpGet("asilar/yaklasan")]
        public async Task<IActionResult> YaklasanAsilariGetir([FromQuery] int gun = 30)
        {
            if (gun < 1 || gun > 365)
                return BadRequest(new { mesaj = "Gün parametresi 1 ile 365 arasında olmalıdır." });

            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var liste = await _asiServisi.YaklasanAsilariGetirAsync(gun, kullaniciId, yetkiliMi);
            return Ok(liste);
        }

        // GET: api/klinik/asilar/Pamuk
        [Authorize(Policy = "ApiYetki")]
        [HttpGet("asilar/{hayvanAdi}")]
        public async Task<IActionResult> AsiTakvimiGetir(string hayvanAdi)
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var takvim = await _asiServisi.HayvanAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, yetkiliMi);
            if (takvim == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı veya bu kaydı görüntüleme yetkiniz yok." });

            return Ok(takvim);
        }

        // GET: api/klinik/randevular?tarih=2026-12-20&durum=Bekliyor&hayvanId=1
        [Authorize(Policy = "ApiYetki")]
        [HttpGet("randevular")]
        public async Task<IActionResult> RandevulariGetir(
            [FromQuery] DateTime? tarih = null,
            [FromQuery] string? durum = null,
            [FromQuery] int? hayvanId = null)
        {
            if (!string.IsNullOrWhiteSpace(durum) && !GecerliDurumlar.Contains(durum.Trim()))
                return BadRequest(new { mesaj = "Geçersiz durum. Geçerli değerler: Bekliyor, Onaylandi, Reddedildi, Tamamlandi." });

            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return Unauthorized();

            var liste = await _randevuServisi.RandevulariGetirAsync(
                kullaniciId,
                User.IsInRole("Admin"),
                User.IsInRole("Veteriner"),
                tarih,
                durum,
                hayvanId);

            return Ok(liste);
        }

        // POST: api/klinik/randevular
        [Authorize(Policy = "ApiYetki")]
        [HttpPost("randevular")]
        public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturIstegiDto istek)
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return Unauthorized();

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId,
                istek.HayvanId,
                istek.VeterinerId,
                istek.HizmetId,
                istek.TarihSaat!.Value);

            if (!sonuc.Basarili)
                return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

            var r = sonuc.Randevu!;
            return Created($"/api/klinik/randevular?hayvanId={r.EvcilHayvanId}", new
            {
                mesaj = sonuc.Mesaj,
                randevu = new
                {
                    r.Id,
                    r.TarihSaat,
                    r.BitisTarihSaat,
                    r.SureDakika,
                    r.Ucret,
                    r.Durum,
                    r.EvcilHayvanId,
                    r.VeterinerId,
                    r.HizmetId
                }
            });
        }

        // GET: api/klinik/rapor/ciro
        [Authorize(Policy = "ApiAdmin")]
        [HttpGet("rapor/ciro")]
        public async Task<IActionResult> CiroRaporuGetir()
        {
            var rapor = await _randevuServisi.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }

        // GET: api/klinik/rapor/ozet?baslangic=2026-12-01&bitis=2026-12-31
        [Authorize(Policy = "ApiAdmin")]
        [HttpGet("rapor/ozet")]
        public async Task<IActionResult> OzetRaporGetir(
            [FromQuery] DateTime? baslangic = null,
            [FromQuery] DateTime? bitis = null)
        {
            if (baslangic.HasValue && bitis.HasValue && bitis.Value.Date < baslangic.Value.Date)
                return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden küçük olamaz." });

            var rapor = await _randevuServisi.OzetRaporGetirAsync(baslangic, bitis);
            return Ok(rapor);
        }

        // GET: api/klinik/rapor/hekim-performans
        [Authorize(Policy = "ApiAdmin")]
        [HttpGet("rapor/hekim-performans")]
        public async Task<IActionResult> HekimPerformansRaporuGetir()
        {
            var rapor = await _randevuServisi.HekimPerformansRaporuGetirAsync();
            return Ok(rapor);
        }
    }
}