using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using VetKlinikApp.Models;

namespace VetKlinikApp.Models
{
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = " Ad Soyad Alanı Zorunludur")]
        [StringLength(200)]
        public string AdSoyad { get; set; } = string.Empty;
        [Required]

        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
        public Veteriner? VeterinerProfili { get; set; }
    }
}