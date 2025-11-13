using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace ResettlementSolution.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Display Name")]
        public string DisplayName { get; set; } = string.Empty;

        [Display(Name = "Last Login")]
        public DateTime? LastLoginAt { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        // Remove the PhoneNumber property as it's already inherited from IdentityUser
        // [StringLength(20)]
        // public string? PhoneNumber { get; set; } // REMOVE THIS LINE

        [StringLength(200)]
        public string? Department { get; set; }

        [StringLength(100)]
        public string? Position { get; set; }
    }
}