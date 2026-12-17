using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.DTO;
using VetKlinikApp.Models;

namespace VetKlinikApp.Services
{
    public class RandevuServisi
    {
        private readonly KlinikDbContext _context;

        private const int SlotDakika = 30;

        public RandevuServisi(KlinikDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return new List<UygunSaatDto>();

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            var gun = tarih.DayOfWeek;
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .Include(v => v.Randevular)
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();

            foreach (var vet in veterinerler)
            {
                var mesai = vet.CalismaSaatleri.FirstOrDefault(c => c.Gun == gun);
                if (mesai == null) continue;

                var baslangic = klinik != null && klinik.AcilisSaati > mesai.BaslangicSaati
                    ? klinik.AcilisSaati
                    : mesai.BaslangicSaati;

                var bitis = klinik != null && klinik.KapanisSaati < mesai.BitisSaati
                    ? klinik.KapanisSaati
                    : mesai.BitisSaati;

                var oGunkuRandevular = vet.Randevular
                    .Where(r => r.TarihSaat.Date == tarih.Date && r.Durum != "Reddedildi")
                    .ToList();

                var bosSaatler = new List<string>();
                var suAnkiSaat = baslangic;

                while (suAnkiSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= bitis)
                {
                    var adayBaslangic = tarih.Date.Add(suAnkiSaat);
                    var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    bool cakismaVar = oGunkuRandevular.Any(r =>
                        adayBaslangic < r.BitisTarihSaat && adayBitis > r.TarihSaat);

                    if (!cakismaVar && adayBaslangic > DateTime.Now)
                    {
                        bosSaatler.Add(suAnkiSaat.ToString(@"hh\:mm"));
                    }

                    suAnkiSaat = suAnkiSaat.Add(TimeSpan.FromMinutes(SlotDakika));
                }

                if (bosSaatler.Any())
                {
                    sonuc.Add(new UygunSaatDto
                    {
                        VeterinerId = vet.Id,
                        VeterinerAdi = vet.AdSoyad,
                        UzmanlikAlani = vet.UzmanlikAlani,
                        CalismaAraligi = $"{baslangic:hh\\:mm} - {bitis:hh\\:mm}",
                        HizmetSureDakika = hizmet.SureDakika,
                        Tarih = tarih.ToString("yyyy-MM-dd"),
                        BosSaatler = bosSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string kullaniciId, int hayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
            if (hayvan == null)
                return (false, "Seçilen evcil hayvan bulunamadı veya size ait değil.", null);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı.", null);

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return (false, "Seçilen veteriner bulunamadı.", null);

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return (false, $"{veteriner.AdSoyad} bu hizmeti vermemektedir.", null);

            if (tarihSaat <= DateTime.Now)
                return (false, "Geçmiş bir tarihe randevu alınamaz.", null);

            var bitisTarihSaat = tarihSaat.AddMinutes(hizmet.SureDakika);
            var mesai = veteriner.CalismaSaatleri.FirstOrDefault(c => c.Gun == tarihSaat.DayOfWeek);

            if (mesai == null || tarihSaat.TimeOfDay < mesai.BaslangicSaati || bitisTarihSaat.TimeOfDay > mesai.BitisSaati)
                return (false, "Veteriner hekim seçilen gün veya saat aralığında çalışmamaktadır.", null);
            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (tarihSaat.TimeOfDay < klinik.AcilisSaati || bitisTarihSaat.TimeOfDay > klinik.KapanisSaati))
                return (false, "Seçilen saat kliniğin çalışma saatleri dışındadır.", null);

            var farkDakika = (int)(tarihSaat.TimeOfDay - mesai.BaslangicSaati).TotalMinutes;
            if (farkDakika < 0 || farkDakika % hizmet.SureDakika != 0)
                return (false, $"Bu hizmet için randevular {mesai.BaslangicSaati:hh\\:mm} itibarıyla {SlotDakika} dakikalık periyotlarla alınabilir.", null);

            bool cakismaVar = veteriner.Randevular.Any(r =>
                r.Durum != "Reddedildi" &&
                tarihSaat < r.BitisTarihSaat &&
                bitisTarihSaat > r.TarihSaat);

            if (cakismaVar)
                return (false, "Seçilen saat aralığında veteriner hekimin başka bir randevusu bulunmaktadır.", null);

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = hayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                TarihSaat = tarihSaat,
                BitisTarihSaat = bitisTarihSaat,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = "Bekliyor"
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return (true, "Randevunuz başarıyla oluşturuldu ve onay bekliyor.", yeniRandevu);
        }

        public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
        {
            return await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == "Onaylandi" || r.Durum == "Tamamlandi")
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new HizmetCiroRaporDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .ToListAsync();
        }
    }
}