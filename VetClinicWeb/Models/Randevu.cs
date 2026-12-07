using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetClinicWeb.Entities;

namespace VetClinicWeb.Models
{

    public enum AppointmentStatus
    {
        Pending = 0, // Bekleme
        Approved = 1, // Onaylandı
        Rejected = 2, // Reddedildi
        Completed = 3, // Tamamlandı
        Cancelled = 4 // İptal Edildi

    }
    public class Randevu
    {
        public int Id { get; set; }
        public int PetId { get; set; }
        public EvcilHayvan Pet { get; set; } = null!;

        public int VetId { get; set; }
        public Veteriner Vet { get; set; } = null!;

        int ServiceId { get; set; }
        public Hizmet Service { get; set; } = null!;

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Fee { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [MaxLength(1000)]
        public string? ExamNotes { get; set; }


    }
}
