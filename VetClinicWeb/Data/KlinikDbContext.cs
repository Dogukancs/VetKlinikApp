using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicWeb.Entities;
using VetClinicWeb.Models;
using static VetClinicWeb.Models.EvcilHayvan;
using static VetClinicWeb.Models.Veteriner;

namespace VetClinicWeb.Data
{
    public class KlinikDbContext : IdentityDbContext<Kullanici>
    {
        public KlinikDbContext(DbContextOptions<KlinikDbContext> options)
            : base(options)
        {
        }

        public DbSet<Klinik> Clinics => Set<Klinik>();
        public DbSet<Hizmet> Services => Set<Hizmet>();
        public DbSet<Veteriner> Veterinarians => Set<Veteriner>();
        public DbSet<VetService> VeterinarianServices => Set<VetService>();
        public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
        public DbSet<EvcilHayvan> Pets => Set<EvcilHayvan>();
        public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
        public DbSet<Randevu> Appointments => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // VeterinarianService Çoka-Çok (N-N) bileşik anahtar
            builder.Entity<VetService>()
                .HasKey(vs => new { vs.VetId, vs.ServiceId });

            builder.Entity<VetService>()
                .HasOne(vs => vs.Vet)
                .WithMany(v => v.VetServices)
                .HasForeignKey(vs => vs.VetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<VetService>()
                .HasOne(vs => vs.Service)
                .WithMany(s => s.VetServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veteriner - Kullanıcı 1-1 ilişkisi
            builder.Entity<Veteriner>()
                .HasOne(v => v.User)
                .WithOne(u => u.VetProfile)
                .HasForeignKey<Veteriner>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu ilişkileri (SQL Server cascade çakışmalarını önlemek için Restrict)
            builder.Entity<Randevu>()
                .HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(a => a.Vet)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
