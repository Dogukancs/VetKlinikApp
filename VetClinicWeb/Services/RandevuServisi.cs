using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.DTO;
using VetKlinikApp.Models;

namespace VetKlinikApp.Services
{
    public class RandevuServisi
    {
        private readonly KlinikDbContext _context;

        public RandevuServisi(KlinikDbContext context)
        {
            _context = context;
        }

        private static (TimeSpan Baslangic, TimeSpan Bitis)? CalismaAraligiHesapla(CalismaSaati? mesai, Klinik? klinik)
        {
            if (mesai == null) return null;

            var baslangic = klinik != null && klinik.AcilisSaati > mesai.BaslangicSaati
                ? klinik.AcilisSaati
                : mesai.BaslangicSaati;

            var bitis = klinik != null && klinik.KapanisSaati < mesai.BitisSaati
                ? klinik.KapanisSaati
                : mesai.BitisSaati;

            if (bitis <= baslangic) return null;

            return (baslangic, bitis);
        }

        public async Task<bool> HizmetVarMiAsync(int hizmetId)
        {
            return await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId);
        }

        public async Task<List<HizmetDto>> HizmetleriGetirAsync()
        {
            return await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();
        }

        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null || hizmet.SureDakika <= 0) return new List<UygunSaatDto>();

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
                var aralik = CalismaAraligiHesapla(mesai, klinik);
                if (aralik == null) continue;

                var (baslangic, bitis) = aralik.Value;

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

                    suAnkiSaat = suAnkiSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));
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

        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu, int DurumKodu)> RandevuOlusturAsync(
            string kullaniciId, int hayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
            if (hayvan == null)
                return (false, "Seçilen evcil hayvan bulunamadı veya size ait değil.", null, 404);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı.", null, 404);

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return (false, "Seçilen veteriner bulunamadı.", null, 404);

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return (false, $"{veteriner.AdSoyad} bu hizmeti vermemektedir.", null, 400);

            tarihSaat = new DateTime(tarihSaat.Year, tarihSaat.Month, tarihSaat.Day, tarihSaat.Hour, tarihSaat.Minute, 0);

            if (tarihSaat <= DateTime.Now)
                return (false, "Geçmiş bir tarihe randevu alınamaz.", null, 400);

            var bitisTarihSaat = tarihSaat.AddMinutes(hizmet.SureDakika);
            if (bitisTarihSaat.Date != tarihSaat.Date)
                return (false, "Randevu bitiş saati gün dışına taşmaktadır.", null, 400);

            var mesai = veteriner.CalismaSaatleri.FirstOrDefault(c => c.Gun == tarihSaat.DayOfWeek);
            if (mesai == null)
                return (false, "Veteriner hekim seçilen günde çalışmamaktadır.", null, 400);

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (tarihSaat.TimeOfDay < klinik.AcilisSaati || bitisTarihSaat.TimeOfDay > klinik.KapanisSaati))
                return (false, "Seçilen saat kliniğin çalışma saatleri dışındadır.", null, 400);

            if (tarihSaat.TimeOfDay < mesai.BaslangicSaati || bitisTarihSaat.TimeOfDay > mesai.BitisSaati)
                return (false, "Veteriner hekim seçilen saat aralığında çalışmamaktadır.", null, 400);

            var aralik = CalismaAraligiHesapla(mesai, klinik);
            if (aralik == null)
                return (false, "Klinik ve veteriner çalışma saatleri bu gün için kesişmemektedir.", null, 400);

            var farkDakika = (int)(tarihSaat.TimeOfDay - aralik.Value.Baslangic).TotalMinutes;
            if (farkDakika < 0 || farkDakika % hizmet.SureDakika != 0)
                return (false, $"Bu hizmet için randevular {aralik.Value.Baslangic:hh\\:mm} itibarıyla {hizmet.SureDakika} dakikalık periyotlarla alınabilir.", null, 400);

            var cakisan = veteriner.Randevular.FirstOrDefault(r =>
                r.Durum != "Reddedildi" &&
                tarihSaat < r.BitisTarihSaat &&
                bitisTarihSaat > r.TarihSaat);

            if (cakisan != null)
                return (false, $"Seçilen saat aralığında {veteriner.AdSoyad} için {cakisan.TarihSaat:HH\\:mm} - {cakisan.BitisTarihSaat:HH\\:mm} saatleri arasında başka bir randevu bulunmaktadır.", null, 409);

            var hayvanCakisan = await _context.Randevular.FirstOrDefaultAsync(r =>
                r.EvcilHayvanId == hayvanId &&
                r.Durum != "Reddedildi" &&
                tarihSaat < r.BitisTarihSaat &&
                bitisTarihSaat > r.TarihSaat);

            if (hayvanCakisan != null)
                return (false, $"{hayvan.Ad} için {hayvanCakisan.TarihSaat:HH\\:mm} - {hayvanCakisan.BitisTarihSaat:HH\\:mm} saatleri arasında zaten başka bir randevu bulunmaktadır.", null, 409);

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

            return (true, "Randevunuz başarıyla oluşturuldu ve onay bekliyor.", yeniRandevu, 201);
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

        public async Task<OzetRaporDto> OzetRaporGetirAsync(DateTime? baslangic = null, DateTime? bitis = null)
        {
            var sorgu = _context.Randevular.AsQueryable();

            if (baslangic.HasValue)
            {
                var bas = baslangic.Value.Date;
                sorgu = sorgu.Where(r => r.TarihSaat >= bas);
            }

            if (bitis.HasValue)
            {
                var bit = bitis.Value.Date.AddDays(1);
                sorgu = sorgu.Where(r => r.TarihSaat < bit);
            }

            var ozetSatirlar = await sorgu
                .GroupBy(r => r.Durum)
                .Select(g => new
                {
                    Durum = g.Key,
                    Sayi = g.Count(),
                    Ciro = g.Sum(r => r.Ucret)
                })
                .ToListAsync();

            return new OzetRaporDto
            {
                BaslangicTarihi = baslangic?.Date,
                BitisTarihi = bitis?.Date,
                ToplamRandevu = ozetSatirlar.Sum(x => x.Sayi),
                BekleyenSayisi = ozetSatirlar.Where(x => x.Durum == "Bekliyor").Sum(x => x.Sayi),
                OnaylananSayisi = ozetSatirlar.Where(x => x.Durum == "Onaylandi").Sum(x => x.Sayi),
                TamamlananSayisi = ozetSatirlar.Where(x => x.Durum == "Tamamlandi").Sum(x => x.Sayi),
                ReddedilenSayisi = ozetSatirlar.Where(x => x.Durum == "Reddedildi").Sum(x => x.Sayi),
                ToplamCiro = ozetSatirlar
                    .Where(x => x.Durum == "Onaylandi" || x.Durum == "Tamamlandi")
                    .Sum(x => x.Ciro)
            };
        }

        public async Task<List<HekimPerformansDto>> HekimPerformansRaporuGetirAsync()
        {
            return await _context.Veterinerler
                .Select(v => new HekimPerformansDto
                {
                    VeterinerId = v.Id,
                    VeterinerAdi = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    TamamlananRandevuSayisi = v.Randevular.Count(r => r.Durum == "Tamamlandi"),
                    ToplamRandevuSayisi = v.Randevular.Count(r => r.Durum != "Reddedildi"),
                    ToplamCiro = v.Randevular
                        .Where(r => r.Durum == "Onaylandi" || r.Durum == "Tamamlandi")
                        .Sum(r => (decimal?)r.Ucret) ?? 0m
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();
        }

        public async Task<List<RandevuDto>> RandevulariGetirAsync(
            string kullaniciId,
            bool adminMi,
            bool veterinerMi,
            DateTime? tarih = null,
            string? durum = null,
            int? hayvanId = null)
        {
            var sorgu = _context.Randevular.AsQueryable();

            if (!adminMi)
            {
                if (veterinerMi)
                    sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
                else
                    sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
            }

            if (tarih.HasValue)
            {
                var bas = tarih.Value.Date;
                var bit = bas.AddDays(1);
                sorgu = sorgu.Where(r => r.TarihSaat >= bas && r.TarihSaat < bit);
            }

            if (!string.IsNullOrWhiteSpace(durum))
            {
                var arananDurum = durum.Trim();
                sorgu = sorgu.Where(r => r.Durum == arananDurum);
            }

            if (hayvanId.HasValue)
            {
                sorgu = sorgu.Where(r => r.EvcilHayvanId == hayvanId.Value);
            }

            return await sorgu
                .OrderByDescending(r => r.TarihSaat)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    TarihSaat = r.TarihSaat,
                    BitisTarihSaat = r.BitisTarihSaat,
                    SureDakika = r.SureDakika,
                    Ucret = r.Ucret,
                    Durum = r.Durum,
                    MuayeneNotu = r.MuayeneNotu,
                    EvcilHayvanId = r.EvcilHayvanId,
                    HayvanAdi = r.EvcilHayvan!.Ad,
                    SahipAdi = r.EvcilHayvan.Sahip!.AdSoyad,
                    VeterinerId = r.VeterinerId,
                    VeterinerAdi = r.Veteriner!.AdSoyad,
                    HizmetId = r.HizmetId,
                    HizmetAdi = r.Hizmet!.Ad
                })
                .ToListAsync();
        }
    }
}