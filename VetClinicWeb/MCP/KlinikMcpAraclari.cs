using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using VetKlinikApp.Services;

namespace VetKlinikApp.MCP
{
    [McpServerToolType]
    public class KlinikMcpAraclari
    {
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

        [McpServerTool, Description("Belirtilen hizmet ve tarih (YYYY-AA-GG) için uygun veterinerleri ve boş randevu saatlerini listeler.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Tarih (Örnek: 2026-12-10)")] string tarih)
        {
            if (!DateTime.TryParse(tarih, out var secilenTarih))
                return "Geçersiz tarih formatı. Lütfen YYYY-AA-GG formatında giriniz.";

            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
            if (!sonuc.Any())
                return "Bu tarih ve hizmet için uygun randevu saati bulunamadı.";

            return JsonSerializer.Serialize(sonuc);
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

            return JsonSerializer.Serialize(takvim);
        }

        [McpServerTool, Description("Evcil hayvan için Bekliyor durumunda yeni bir randevu oluşturur. Çakışma varsa nedenini açıklar.")]
        public async Task<string> randevu_olustur(
            [Description("Evcil hayvan ID")] int hayvanId,
            [Description("Veteriner ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarih ve saati (Örnek: 2026-12-10 14:30)")] string tarihSaat)
        {
            var kullaniciId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(kullaniciId))
                return "Yetkisiz erişim. Randevu oluşturmak için giriş yapmalısınız.";

            if (!DateTime.TryParse(tarihSaat, out var randevuZamani))
                return "Tarih ve saat formatı anlaşılamadı. Örnek: 2026-12-10 14:30";

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId, hayvanId, veterinerId, hizmetId, randevuZamani);

            return sonuc.Mesaj;
        }
    }
}