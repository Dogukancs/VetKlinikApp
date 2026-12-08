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

        public async Task<HayvanAsiTakvimiDto?> HayvanAsiTakvimiGetirAsync(string hayvanAdi, string? kullaniciId = null, bool yetkiliMi = false)
        {
            var sorgu = _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Where(h => h.Ad.ToLower() == hayvanAdi.Trim().ToLower());

            if (!yetkiliMi && !string.IsNullOrEmpty(kullaniciId))
            {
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
    }
}