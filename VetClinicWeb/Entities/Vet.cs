using System.ComponentModel.DataAnnotations;

namespace VetClinicWeb.Entities
{
    public class Vet
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public int ClinicId { get; set; }

        public Clinic Clinic { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Speciality { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Bio { get; set; }

        public ICollection<VetService> Services { get; set; } = new List<Service>();>
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<VetAvailability> VetAvailabilities { get; set; } = new List<VetAvailability>();

        public class VetService
        {
            public int VetId { get; set; }
            public Vet Vet { get; set; } = null!;
            public int ServiceId { get; set; }
            public Service Service { get; set; } = null!;
        }

        public class VetAvailability
        {
            public int Id { get; set; }
            public int VetId { get; set; }
            public Vet Vet { get; set; } = null!;
            public DayOfWeek DayOfWeek { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
        }
    }
}
