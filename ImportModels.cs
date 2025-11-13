using System.ComponentModel.DataAnnotations;

namespace ResettlementSolution.Models
{
    public class AffectedPersonImport
    {
        [Required(ErrorMessage = "Full Name is required")]
        [MaxLength(150, ErrorMessage = "Full Name cannot exceed 150 characters")]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(150, ErrorMessage = "Father/Husband Name cannot exceed 150 characters")]
        public string? FatherName { get; set; }

        [MaxLength(50, ErrorMessage = "CNIC/Passport cannot exceed 50 characters")]
        public string? GovernmentId { get; set; }

        [MaxLength(50, ErrorMessage = "Contact Phone cannot exceed 50 characters")]
        public string? ContactPhone { get; set; }

        [MaxLength(250, ErrorMessage = "Address cannot exceed 250 characters")]
        public string? Address { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Land Area must be a positive number")]
        public decimal? LandArea { get; set; }

        [MaxLength(500, ErrorMessage = "Land Location cannot exceed 500 characters")]
        public string? LandLocation { get; set; }

        [MaxLength(50, ErrorMessage = "Property Type cannot exceed 50 characters")]
        public string? PropertyType { get; set; }

        [Required(ErrorMessage = "Community Name is required")]
        [MaxLength(100, ErrorMessage = "Community Name cannot exceed 100 characters")]
        public string CommunityName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Project Code is required")]
        public string ProjectCode { get; set; } = string.Empty;
    }

    public class AllowancePaymentImport
    {
        [Required(ErrorMessage = "Person CNIC is required")]
        public string PersonGovernmentId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Allowance Type Name is required")]
        public string AllowanceTypeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        public string? PaymentStatus { get; set; } = "Pending";

        public DateTime? PaymentDate { get; set; }

        [MaxLength(500, ErrorMessage = "Remarks cannot exceed 500 characters")]
        public string? Remarks { get; set; }
    }

    public class ImportResult
    {
        public int TotalRecords { get; set; }
        public int Successful { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }
}