using System.ComponentModel.DataAnnotations;
using VetClinicWeb.Entities;

namespace VetClinicWeb.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public Kullanici User { get; set; } = null!;

        public int ClinicId { get; set; }

        public Klinik Clinic { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Speciality { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Bio { get; set; }

        public ICollection<VetService> Services { get; set; } = new List<Hizmet>();>
        public ICollection<Randevu> Appointments { get; set; } = new List<Randevu>();
        public ICollection<VetAvailability> VetAvailabilities { get; set; } = new List<VetAvailability>();

        public class VetService
        {
            public int VetId { get; set; }
            public Veteriner Vet { get; set; } = null!;
            public int ServiceId { get; set; }
            public Hizmet Service { get; set; } = null!;
        }

        public class VetAvailability
        {
            public int Id { get; set; }
            public int VetId { get; set; }
            public Veteriner Vet { get; set; } = null!;
            public DayOfWeek DayOfWeek { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
        }
    }
}
