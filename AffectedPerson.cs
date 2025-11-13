using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace ResettlementSolution.Models
{
    public class AffectedPerson
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PersonId { get; set; }

        // Personal Information
        [Required(ErrorMessage = "Full Name is required")]
        [MaxLength(150, ErrorMessage = "Full Name cannot exceed 150 characters")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(150, ErrorMessage = "Father/Husband Name cannot exceed 150 characters")]
        [Display(Name = "Father/Husband Name")]
        public string? FatherName { get; set; }

        [MaxLength(50, ErrorMessage = "CNIC/Passport cannot exceed 50 characters")]
        [Display(Name = "CNIC/Passport")]
        public string? GovernmentId { get; set; }

        [MaxLength(10, ErrorMessage = "Gender cannot exceed 10 characters")]
        [Display(Name = "Gender")]
        public string? Gender { get; set; } // Male, Female, Other

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        // Contact Information
        [MaxLength(50, ErrorMessage = "Contact Phone cannot exceed 50 characters")]
        [Display(Name = "Contact Phone")]
        public string? ContactPhone { get; set; }

        [MaxLength(250, ErrorMessage = "Address cannot exceed 250 characters")]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        // Property Information
        [Display(Name = "Land Area (Acres)")]
        [Range(0, double.MaxValue, ErrorMessage = "Land Area must be a positive number")]
        public decimal? LandArea { get; set; }

        [Required(ErrorMessage = "Khasra No. is required")]
        [MaxLength(100, ErrorMessage = "Khasra No. cannot exceed 100 characters")]
        [Display(Name = "Khasra No. (Land ID)")]
        public string KhasraNo { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "Land Location cannot exceed 500 characters")]
        [Display(Name = "Land Location")]
        public string? LandLocation { get; set; }

        [MaxLength(50, ErrorMessage = "Property Type cannot exceed 50 characters")]
        [Display(Name = "Property Type")]
        public string? PropertyType { get; set; } // Residential, Agricultural, Commercial, Industrial

        // NEW: Voucher-related Location Details
        [MaxLength(100, ErrorMessage = "Tehsil cannot exceed 100 characters")]
        [Display(Name = "Tehsil")]
        public string? Tehsil { get; set; } = "Ealeh Jang";

        [MaxLength(100, ErrorMessage = "District cannot exceed 100 characters")]
        [Display(Name = "District")]
        public string? District { get; set; } = "Attock";

        [MaxLength(100, ErrorMessage = "Village cannot exceed 100 characters")]
        [Display(Name = "Village")]
        public string? Village { get; set; }

        [MaxLength(100, ErrorMessage = "Mauza cannot exceed 100 characters")]
        [Display(Name = "Mauza")]
        public string? Mauza { get; set; }

        [MaxLength(100, ErrorMessage = "Patwari Circle cannot exceed 100 characters")]
        [Display(Name = "Patwari Circle")]
        public string? PatwariCircle { get; set; }

        // NEW: Additional Land Details for Vouchers
        [MaxLength(100, ErrorMessage = "Land Type cannot exceed 100 characters")]
        [Display(Name = "Land Type")]
        public string? LandType { get; set; } // Agricultural, Residential, Commercial

        [MaxLength(100, ErrorMessage = "Soil Type cannot exceed 100 characters")]
        [Display(Name = "Soil Type")]
        public string? SoilType { get; set; }

        [Display(Name = "Market Value per Acre")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MarketValuePerAcre { get; set; }

        [Display(Name = "Total Land Value")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? TotalLandValue { get; set; }

        // NEW: Compensation Details
        [Display(Name = "Compensation Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? CompensationAmount { get; set; }

        [MaxLength(50, ErrorMessage = "Compensation Type cannot exceed 50 characters")]
        [Display(Name = "Compensation Type")]
        public string? CompensationType { get; set; } // Cash, Land, Both

        [Display(Name = "Compensation Date")]
        [DataType(DataType.Date)]
        public DateTime? CompensationDate { get; set; }

        // NEW: Legal and Documentation Details
        [MaxLength(100, ErrorMessage = "Mutation Number cannot exceed 100 characters")]
        [Display(Name = "Mutation Number")]
        public string? MutationNumber { get; set; }

        [MaxLength(100, ErrorMessage = "Fard Number cannot exceed 100 characters")]
        [Display(Name = "Fard Number")]
        public string? FardNumber { get; set; }

        [Display(Name = "Fard Date")]
        [DataType(DataType.Date)]
        public DateTime? FardDate { get; set; }

        [MaxLength(100, ErrorMessage = "Jamabandi Number cannot exceed 100 characters")]
        [Display(Name = "Jamabandi Number")]
        public string? JamabandiNumber { get; set; }

        // Additional Information
        [MaxLength(50, ErrorMessage = "Register No. cannot exceed 50 characters")]
        [Display(Name = "Register No.")]
        public string? RegisterNo { get; set; }

        [MaxLength(50, ErrorMessage = "Item No. cannot exceed 50 characters")]
        [Display(Name = "Item No.")]
        public string? ItemNo { get; set; }

        [MaxLength(1000, ErrorMessage = "Damages Details cannot exceed 1000 characters")]
        [Display(Name = "Damages Details")]
        public string? DamagesDetails { get; set; }

        [MaxLength(500, ErrorMessage = "Remarks cannot exceed 500 characters")]
        [Display(Name = "Remarks")]
        public string? Remarks { get; set; }

        // Profile Image
        [MaxLength(255, ErrorMessage = "Profile Image Path cannot exceed 255 characters")]
        [Display(Name = "Profile Image Path")]
        public string? ProfileImagePath { get; set; }

        [NotMapped]
        [Display(Name = "Profile Image")]
        public IFormFile? ProfileImageFile { get; set; }

        // Deceased Status
        [Display(Name = "Is Deceased")]
        public bool IsDeceased { get; set; } = false;

        [DataType(DataType.Date)]
        [Display(Name = "Date of Death")]
        public DateTime? DateOfDeath { get; set; }

        // Relationships
        [Required(ErrorMessage = "Community is required")]
        [Display(Name = "Community")]
        public int CommunityId { get; set; }

        [ForeignKey("CommunityId")]
        public Community? Community { get; set; }

        [Required(ErrorMessage = "Project is required")]
        [Display(Name = "Project")]
        public int ProjectId { get; set; }

        [ForeignKey("ProjectId")]
        public Project? Project { get; set; }

        // Navigation Properties
        public ICollection<AllowancePayment>? AllowancePayments { get; set; }

        // Audit Fields
        [MaxLength(100, ErrorMessage = "Created By cannot exceed 100 characters")]
        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // NEW: Updated audit field
        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        // Computed Properties
        [NotMapped]
        [Display(Name = "Age")]
        public string? Age
        {
            get
            {
                if (IsDeceased || !DateOfBirth.HasValue)
                    return null;

                var today = DateTime.Today;
                var birthDate = DateOfBirth.Value;

                int years = today.Year - birthDate.Year;
                int months = today.Month - birthDate.Month;
                int days = today.Day - birthDate.Day;

                if (days < 0)
                {
                    months--;
                    days += DateTime.DaysInMonth(today.Year, today.Month == 1 ? 12 : today.Month - 1);
                }

                if (months < 0)
                {
                    years--;
                    months += 12;
                }

                return $"{years} years, {months} months, {days} days";
            }
        }

        [NotMapped]
        [Display(Name = "Age at Death")]
        public string? AgeAtDeath
        {
            get
            {
                if (!IsDeceased || !DateOfBirth.HasValue || !DateOfDeath.HasValue)
                    return null;

                var deathDate = DateOfDeath.Value;
                var birthDate = DateOfBirth.Value;

                int years = deathDate.Year - birthDate.Year;
                int months = deathDate.Month - birthDate.Month;
                int days = deathDate.Day - birthDate.Day;

                if (days < 0)
                {
                    months--;
                    days += DateTime.DaysInMonth(deathDate.Year, deathDate.Month == 1 ? 12 : deathDate.Month - 1);
                }

                if (months < 0)
                {
                    years--;
                    months += 12;
                }

                return $"{years} years, {months} months, {days} days";
            }
        }

        [NotMapped]
        [Display(Name = "Status")]
        public string Status => IsDeceased ? "Deceased" : "Active";

        [NotMapped]
        [Display(Name = "Total Allowances")]
        public decimal TotalAllowances => AllowancePayments?.Sum(ap => ap.Amount) ?? 0;

        [NotMapped]
        [Display(Name = "Paid Amount")]
        public decimal PaidAmount => AllowancePayments?.Where(ap => ap.PaymentStatus?.Name == "Paid").Sum(ap => ap.Amount) ?? 0;

        [NotMapped]
        [Display(Name = "Pending Amount")]
        public decimal PendingAmount => AllowancePayments?.Where(ap => ap.PaymentStatus?.Name == "Pending").Sum(ap => ap.Amount) ?? 0;

        // NEW: Computed properties for voucher generation
        [NotMapped]
        [Display(Name = "Full Location")]
        public string FullLocation => $"{Village ?? "Unknown"}, {Tehsil ?? "Ealeh Jang"}, {District ?? "Attock"}";

        [NotMapped]
        [Display(Name = "Land Description")]
        public string LandDescription => $"{LandArea?.ToString("F2") ?? "N/A"} acres, {LandType ?? "Agricultural"}, {SoilType ?? "Normal"} soil";

        [NotMapped]
        [Display(Name = "Compensation Status")]
        public string CompensationStatus
        {
            get
            {
                if (CompensationAmount.HasValue && CompensationAmount > 0)
                {
                    return CompensationDate.HasValue ? "Paid" : "Approved";
                }
                return "Pending";
            }
        }

        // Validation Methods
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            // Validate that Date of Death is after Date of Birth
            if (IsDeceased && DateOfDeath.HasValue && DateOfBirth.HasValue)
            {
                if (DateOfDeath.Value <= DateOfBirth.Value)
                {
                    results.Add(new ValidationResult("Date of Death must be after Date of Birth.", new[] { nameof(DateOfDeath) }));
                }
            }

            // Validate that if Date of Death is provided, IsDeceased must be true
            if (DateOfDeath.HasValue && !IsDeceased)
            {
                results.Add(new ValidationResult("Is Deceased must be checked if Date of Death is provided.", new[] { nameof(IsDeceased) }));
            }

            // Validate that Date of Birth is not in the future
            if (DateOfBirth.HasValue && DateOfBirth.Value > DateTime.Today)
            {
                results.Add(new ValidationResult("Date of Birth cannot be in the future.", new[] { nameof(DateOfBirth) }));
            }

            // Validate that Date of Death is not in the future
            if (DateOfDeath.HasValue && DateOfDeath.Value > DateTime.Today)
            {
                results.Add(new ValidationResult("Date of Death cannot be in the future.", new[] { nameof(DateOfDeath) }));
            }

            // Validate land value calculation
            if (LandArea.HasValue && MarketValuePerAcre.HasValue)
            {
                var calculatedValue = LandArea.Value * MarketValuePerAcre.Value;
                if (TotalLandValue.HasValue && Math.Abs(calculatedValue - TotalLandValue.Value) > 0.01m)
                {
                    results.Add(new ValidationResult($"Total Land Value should be {calculatedValue:C} based on {LandArea} acres × {MarketValuePerAcre:C}/acre.", new[] { nameof(TotalLandValue) }));
                }
            }

            return results;
        }

        // Helper Methods
        public string GetStatusColor()
        {
            return IsDeceased ? "red" : "green";
        }

        public string GetStatusBadgeClass()
        {
            return IsDeceased ? "bg-red-100 text-red-800" : "bg-green-100 text-green-800";
        }

        public string GetCompensationStatusColor()
        {
            return CompensationStatus switch
            {
                "Paid" => "green",
                "Approved" => "blue",
                _ => "yellow"
            };
        }

        public string GetCompensationStatusBadgeClass()
        {
            return CompensationStatus switch
            {
                "Paid" => "bg-green-100 text-green-800",
                "Approved" => "bg-blue-100 text-blue-800",
                _ => "bg-yellow-100 text-yellow-800"
            };
        }

        public string GetDisplayImage()
        {
            return !string.IsNullOrEmpty(ProfileImagePath) ? ProfileImagePath : "/images/default-profile.png";
        }

        public bool HasAllowancePayments()
        {
            return AllowancePayments?.Any() == true;
        }

        public int GetAllowancePaymentCount()
        {
            return AllowancePayments?.Count ?? 0;
        }

        // NEW: Method to calculate total land value
        public void CalculateTotalLandValue()
        {
            if (LandArea.HasValue && MarketValuePerAcre.HasValue)
            {
                TotalLandValue = LandArea.Value * MarketValuePerAcre.Value;
            }
        }

        // NEW: Method to get complete address for vouchers
        public string GetCompleteAddress()
        {
            var parts = new List<string>();

            if (!string.IsNullOrEmpty(Address))
                parts.Add(Address);
            if (!string.IsNullOrEmpty(Village))
                parts.Add($"Village: {Village}");
            if (!string.IsNullOrEmpty(Tehsil))
                parts.Add($"Tehsil: {Tehsil}");
            if (!string.IsNullOrEmpty(District))
                parts.Add($"District: {District}");

            return string.Join(", ", parts);
        }

        // NEW: Method to get land details for vouchers
        public string GetLandDetails()
        {
            var details = new List<string>();

            if (LandArea.HasValue)
                details.Add($"{LandArea.Value:F2} acres");
            if (!string.IsNullOrEmpty(LandType))
                details.Add(LandType);
            if (!string.IsNullOrEmpty(SoilType))
                details.Add(SoilType);
            if (!string.IsNullOrEmpty(KhasraNo))
                details.Add($"Khasra: {KhasraNo}");

            return string.Join(" | ", details);
        }

        public override string ToString()
        {
            return $"{FullName} ({GovernmentId}) - {Community?.Name} - {FullLocation}";
        }
    }
}