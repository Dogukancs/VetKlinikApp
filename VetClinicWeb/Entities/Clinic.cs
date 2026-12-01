using System.ComponentModel.DataAnnotations;

namespace VetClinicWeb.Entities
{
    public class Clinic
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


        public ICollection<Service> Services { get; set; } = new List<Service>();
        public ICollection<Vet> Vets { get; set; } = new List<Vet>();

    }
}
