using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetClinicWeb.Models;

namespace VetClinicWeb.Entities
{
    public class Hizmet
    {
        public int Id { get; set; }
        public int ClinicId { get; set; }

        public Klinik Clinic { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Range (5 , 480)]
        public int DurationMin { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        [Range (0 , 10000)]
        public decimal price { get; set; }

        public ICollection<Randevu> Appointments { get; set; } = new List<Randevu>();

        public ICollection<Veteriner> Vets { get; set; } = new List<Veteriner>();
        
    }
}
