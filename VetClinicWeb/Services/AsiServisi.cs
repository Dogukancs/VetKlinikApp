using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.DTO;

namespace VetKlinikApp.Services
{
    public class AsiServisi
    {
        private readonly KlinikDbContext _context;

        public AsiServisi(KlinikDbContext context)
        {
            _context = context;
        }

        public async Task<HayvanAsiTakvimiDto?> HayvanAsiTakvimiGetirAsync(
            string hayvanAdi, string? kullaniciId = null, bool yetkiliMi = false)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi)) return null;

            var arananAd = hayvanAdi.Trim().ToLower();

            var sorgu = _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Where(h => h.Ad.ToLower() == arananAd);

            if (!yetkiliMi)
            {
                if (string.IsNullOrEmpty(kullaniciId)) return null;
                sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync();
            if (hayvan == null) return null;

            var bugun = DateTime.Today;

            return new HayvanAsiTakvimiDto
            {
                HayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                GecmisAsilar = hayvan.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => new AsiKaydiDto
                    {
                        AsiAdi = a.AsiAdi,
                        YapildigiTarih = a.YapildigiTarih,
                        SonrakiDozTarihi = a.SonrakiDozTarihi,
                        Notlar = a.Notlar
                    }).ToList(),
                YaklasanAsilar = hayvan.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new AsiKaydiDto
                    {
                        AsiAdi = a.AsiAdi,
                        YapildigiTarih = a.YapildigiTarih,
                        SonrakiDozTarihi = a.SonrakiDozTarihi,
                        Notlar = a.Notlar
                    }).ToList()
            };
        }

        public async Task<List<YaklasanAsiDto>> YaklasanAsilariGetirAsync(
            int gun = 30, string? kullaniciId = null, bool yetkiliMi = false)
        {
            var bugun = DateTime.Today;
            var bitisSiniri = bugun.AddDays(gun + 1);

            var sorgu = _context.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi != null &&
                            a.SonrakiDozTarihi >= bugun &&
                            a.SonrakiDozTarihi < bitisSiniri);

            if (!yetkiliMi)
            {
                if (string.IsNullOrEmpty(kullaniciId)) return new List<YaklasanAsiDto>();
                sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
            }

            var kayitlar = await sorgu
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    a.EvcilHayvanId,
                    HayvanAdi = a.EvcilHayvan!.Ad,
                    Tur = a.EvcilHayvan.Tur,
                    SahipAdi = a.EvcilHayvan.Sahip!.AdSoyad,
                    a.AsiAdi,
                    a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi!.Value,
                    a.Notlar
                })
                .ToListAsync();

            return kayitlar.Select(a => new YaklasanAsiDto
            {
                EvcilHayvanId = a.EvcilHayvanId,
                HayvanAdi = a.HayvanAdi,
                Tur = a.Tur,
                SahipAdi = a.SahipAdi,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                KalanGun = (a.SonrakiDozTarihi.Date - bugun).Days,
                Notlar = a.Notlar
            }).ToList();
        }
    }
}