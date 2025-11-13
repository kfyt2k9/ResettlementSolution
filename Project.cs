using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models
{
    public class Project
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProjectId { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Location { get; set; } = string.Empty;

        public string? Description { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        // Voucher/Company Details
        [MaxLength(200)]
        public string? CompanyName { get; set; } = "National Grid Company (NGC) of Pakistan Limited (Formerly NTDC)";

        [MaxLength(500)]
        public string? CompanyLogoPath { get; set; }

        [MaxLength(500)]
        public string? VoucherDescriptionTemplate { get; set; } = "Individual Payment Voucher for Payment to be made on account of Resettlement Allowances under Resettlement Action Plan of {ProjectName}";

        // Approval Information
        [MaxLength(1000)]
        public string? ApprovalInfo1 { get; set; }

        [MaxLength(1000)]
        public string? ApprovalInfo2 { get; set; }

        [MaxLength(1000)]
        public string? ApprovalInfo3 { get; set; }

        // Default Location
        [MaxLength(100)]
        public string? DefaultTehsil { get; set; }

        [MaxLength(100)]
        public string? DefaultDistrict { get; set; }

        // Signature Fields
        [MaxLength(100)]
        public string? DefaultPreparedBy { get; set; }

        [MaxLength(100)]
        public string? DefaultCheckedBy { get; set; }

        [MaxLength(100)]
        public string? DefaultApprovedBy { get; set; }

        [MaxLength(100)]
        public string? DefaultAuthorizedBy { get; set; }

        // Soft-delete fields
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
        [MaxLength(100)]
        public string? DeletedBy { get; set; }

        // Navigation properties
        public ICollection<Community>? Communities { get; set; }
        public ICollection<AllowanceType>? AllowanceTypes { get; set; }
        public ICollection<ProjectLandOwner>? LandOwners { get; set; }
        public ICollection<Voucher>? Vouchers { get; set; } // Make sure this exists

        [NotMapped]
        public int TotalAffectedPeople => Communities?
            .SelectMany(c => c.AffectedPeople ?? new List<AffectedPerson>())
            .Count() ?? 0;

        [NotMapped]
        public int TotalLandOwners => LandOwners?.Count ?? 0;

        [NotMapped]
        public int TotalCommunities => Communities?.Count ?? 0;

        [NotMapped]
        public int TotalVouchers => Vouchers?.Where(v => v.Status != "Deleted").Count() ?? 0; // Only count non-deleted


    }
}