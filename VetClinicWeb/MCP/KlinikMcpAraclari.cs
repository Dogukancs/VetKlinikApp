using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetKlinikApp.Services;

namespace VetKlinikApp.MCP
{
    [McpServerToolType]
    public class KlinikMcpAraclari
    {
        private static readonly JsonSerializerOptions JsonAyar = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly string[] TarihFormatlari =
        {
            "yyyy-MM-dd",
            "dd.MM.yyyy",
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-ddTHH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "dd.MM.yyyy HH:mm"
        };

        private readonly RandevuServisi _randevuServisi;
        private readonly AsiServisi _asiServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public KlinikMcpAraclari(
            RandevuServisi randevuServisi,
            AsiServisi asiServisi,
            IHttpContextAccessor httpContextAccessor)
        {
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        private static bool TarihAyristir(string girdi, out DateTime sonuc)
        {
            if (DateTime.TryParseExact(
                    girdi.Trim(),
                    TarihFormatlari,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out sonuc))
                return true;

            return DateTime.TryParse(
                girdi.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out sonuc);
        }

        [McpServerTool, Description("Belirtilen hizmet ve tarih (YYYY-AA-GG) için uygun veterinerleri ve boş randevu saatlerini listeler.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Tarih (Örnek: 2026-12-20)")] string tarih)
        {
            if (!TarihAyristir(tarih, out var secilenTarih))
                return "Geçersiz tarih formatı. Lütfen YYYY-AA-GG formatında giriniz.";

            if (!await _randevuServisi.HizmetVarMiAsync(hizmetId))
                return "Belirtilen hizmet ID bulunamadı.";

            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
            if (!sonuc.Any())
                return "Bu tarih ve hizmet için uygun randevu saati bulunamadı.";

            return JsonSerializer.Serialize(sonuc, JsonAyar);
        }

        [McpServerTool, Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşı takvimini getirir.")]
        public async Task<string> asi_takvimi(
            [Description("Evcil hayvanın adı (Örnek: Pamuk)")] string hayvanAdi)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var kullaniciId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return "Yetkisiz erişim. Lütfen önce sisteme giriş yapın.";

            bool yetkiliMi = user!.IsInRole("Admin") || user.IsInRole("Veteriner");
            var takvim = await _asiServisi.HayvanAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, yetkiliMi);

            if (takvim == null)
                return $"'{hayvanAdi}' isimli bir evcil hayvanınız bulunamadı.";

            return JsonSerializer.Serialize(takvim, JsonAyar);
        }

        [McpServerTool, Description("Evcil hayvan için Bekliyor durumunda yeni bir randevu oluşturur. Çakışma varsa nedenini açıklar.")]
        public async Task<string> randevu_olustur(
            [Description("Evcil hayvan ID")] int hayvanId,
            [Description("Veteriner ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarih ve saati (Örnek: 2026-12-20 14:30)")] string tarihSaat)
        {
            var kullaniciId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return "Yetkisiz erişim. Randevu oluşturmak için giriş yapmalısınız.";

            if (!TarihAyristir(tarihSaat, out var randevuZamani))
                return "Tarih ve saat formatı anlaşılamadı. Örnek: 2026-12-20 14:30";

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId, hayvanId, veterinerId, hizmetId, randevuZamani);

            return sonuc.Mesaj;
        }

        [McpServerTool, Description("Giriş yapmış kullanıcının yetkisine göre aktif ve geçmiş randevularını listeler.")]
        public async Task<string> randevularim(
            [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, Tamamlandi")] string? durum = null)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var kullaniciId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return "Yetkisiz erişim. Lütfen önce sisteme giriş yapın.";

            var liste = await _randevuServisi.RandevulariGetirAsync(
                kullaniciId,
                user!.IsInRole("Admin"),
                user.IsInRole("Veteriner"),
                durum: string.IsNullOrWhiteSpace(durum) ? null : durum);

            if (!liste.Any())
                return "Kayıtlı randevunuz bulunamadı.";

            return JsonSerializer.Serialize(liste, JsonAyar);
        }
    }
}