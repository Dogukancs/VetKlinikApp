using System.ComponentModel.DataAnnotations;

namespace VetKlinikApp.DTO
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }

    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string CalismaAraligi { get; set; } = string.Empty;
        public int HizmetSureDakika { get; set; }
        public string Tarih { get; set; } = string.Empty;
        public List<string> BosSaatler { get; set; } = new();
    }

    public class AsiKaydiDto
    {
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class YaklasanAsiDto
    {
        public int EvcilHayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string SahipAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime SonrakiDozTarihi { get; set; }
        public int KalanGun { get; set; }
        public string? Notlar { get; set; }
    }

    public class HayvanAsiTakvimiDto
    {
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
    }

    public class HizmetCiroRaporDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class OzetRaporDto
    {
        public DateTime? BaslangicTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }
        public int ToplamRandevu { get; set; }
        public int BekleyenSayisi { get; set; }
        public int OnaylananSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public int ReddedilenSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class HekimPerformansDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public int TamamlananRandevuSayisi { get; set; }
        public int ToplamRandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public DateTime TarihSaat { get; set; }
        public DateTime BitisTarihSaat { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? MuayeneNotu { get; set; }
        public int EvcilHayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string SahipAdi { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
    }

    public class RandevuOlusturIstegiDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
        public int HayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
        public int VeterinerId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
        public DateTime? TarihSaat { get; set; }
    }
}