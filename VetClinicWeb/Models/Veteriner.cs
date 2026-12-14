using System.ComponentModel.DataAnnotations;
using VetKlinikApp.Models;

namespace VetKlinikApp.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Veteriner adı zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        public string? KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<CalismaSaati> CalismaSaatleri { get; set; } = new();
        public List<Randevu> Randevular { get; set; } = new();
    }
}