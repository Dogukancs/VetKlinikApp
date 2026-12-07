using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using VetClinicWeb.Models;

namespace VetKlinikApp.Models
{
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = " Ad Soyad Alanı Zorunludur")]
        [StringLength(200)]
        public string Ad { get; set; } = string.Empty;
        [Required]
        public string Soyad { get; set; } = string.Empty;

        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
        public Veteriner? VeterinerProfili { get; set; }
    }
}