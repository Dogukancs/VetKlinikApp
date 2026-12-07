using System.ComponentModel.DataAnnotations;
using VetClinicWeb.Entities;

namespace VetClinicWeb.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Adress { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        TimeSpan OpeningTime { get; set; }
        TimeSpan ClosingTime { get; set; }


        public ICollection<Hizmet> Services { get; set; } = new List<Hizmet>();
        public ICollection<Veteriner> Vets { get; set; } = new List<Veteriner>();

    }
}
