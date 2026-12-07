using System.ComponentModel.DataAnnotations;

namespace VetClinicWeb.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;

        public Kullanici Owner { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Species { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Breed { get; set; } = string.Empty;

        public DateTime BirthDate { get; set; }

        [Range(0.05, 500)]
        public double Weight { get; set; }

        [MaxLength(300)]
        public string? ImageUrl { get; set; }

        public ICollection<Randevu> Appointments { get; set; } = new List<Randevu>();
        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();

        public class Vaccination
        {
            public int Id { get; set; }
            public int PetId { get; set; }
            public EvcilHayvan Pet { get; set; } = null!;
            [Required]
            [MaxLength(150)]
            public string Name { get; set; } = string.Empty;

            public DateTime AplliedDate { get; set; }
            public DateTime? NextDueDate { get; set; }

            [MaxLength(300)]
            public string? Notes { get; set; }
        }
    }
}
