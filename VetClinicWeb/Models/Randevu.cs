using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinikApp.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public DateTime TarihSaat { get; set; }

        public DateTime BitisTarihSaat { get; set; }
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Ucret { get; set; }

        // Bekliyor, Onaylandi, Reddedildi, Tamamlandi
        [StringLength(20)]
        public string Durum { get; set; } = "Bekliyor";

        [StringLength(500)]
        public string? MuayeneNotu { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}