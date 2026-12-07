using System.ComponentModel.DataAnnotations;
using VetClinicWeb.Models;

namespace VetKlinikApp.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik Adı Alanı Zorunludur")]
        [MaxLength(100)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = " Adres Zorunludur")]
        [MaxLength(200)]
        public string Adres { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz")]
        public string? PhoneNumber { get; set; }
        
        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0); // Default: 09:00
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0); // Default: 18:00

        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();

    }
}
