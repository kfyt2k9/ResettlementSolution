using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models
{
    public class ProjectLandOwner
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LandOwnerId { get; set; }

        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? ContactPhone { get; set; }

        [MaxLength(250)]
        public string? Address { get; set; }

        [MaxLength(50)]
        public string? GovernmentId { get; set; }

        [MaxLength(150)]
        public string? FatherName { get; set; }

        // Land details
        [Required]
        public decimal LandArea { get; set; } // in Acres

        [Required, MaxLength(500)]
        public string LandLocation { get; set; } = string.Empty;

        [MaxLength(50)]
        public string LandType { get; set; } = "Agricultural"; // Agricultural, Residential, Commercial

        // Payment details
        public decimal LandValue { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }

        public int PaymentStatusId { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }

        [MaxLength(500)]
        public string? Remarks { get; set; }

        // Relationships
        [Required]
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ADD THIS NAVIGATION PROPERTY FOR CUSTOM FIELDS
        public ICollection<LandOwnerCustomValue>? CustomValues { get; set; }
    }
}