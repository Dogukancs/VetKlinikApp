namespace VetKlinikApp.DTO
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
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
}