using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;


namespace VetClinicWeb.Entities
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;
        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
        public Vet? VetProfile { get; set; }

    }

}
