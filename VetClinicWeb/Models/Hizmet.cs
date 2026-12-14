using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetKlinikApp.Models;

namespace VetKlinikApp.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Aciklama { get; set; }

        [Range(10, 240, ErrorMessage = "Süre 10 ile 240 dakika arasında olmalıdır.")]
        public int SureDakika { get; set; } = 30;

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 50000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        public decimal Ucret { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public List<Veteriner> Veterinerler { get; set; } = new();
    }
}