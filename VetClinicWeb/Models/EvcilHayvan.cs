using System.ComponentModel.DataAnnotations;
using VetClinicWeb.Models;

namespace VetKlinikApp.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public double Kilo { get; set; }

        public string? FotografYolu { get; set; }

        public string SahipId { get; set; } = string.Empty;
        public Kullanici? Sahip { get; set; }

        public List<AsiKaydi> AsiKayitlari { get; set; } = new();
        public List<Randevu> Randevular { get; set; } = new();
    }
}