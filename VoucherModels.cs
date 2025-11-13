using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models
{
    public class Voucher
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int VoucherId { get; set; }

        [Required, MaxLength(50)]
        public string VoucherNumber { get; set; } = string.Empty;

        [Required]
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public int? AllowanceTypeId { get; set; }
        public AllowanceType? AllowanceType { get; set; }

        [Required, MaxLength(20)]
        public string VoucherType { get; set; } = "Individual"; // Individual, Batch

        [Required, MaxLength(20)]
        public string Status { get; set; } = "Draft"; // Draft, Generated, Printed, Archived, Edited

        public int TotalPersons { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public DateTime VoucherDate { get; set; } = DateTime.Today;

        [MaxLength(500)]
        public string? Remarks { get; set; }

        // Editable voucher header fields
        [MaxLength(100)]
        public string? CompanyName { get; set; } = "National Grid Company (NGC) of Pakistan Limited (Formerly NTDC)";

        [MaxLength(200)]
        public string? VoucherTitle { get; set; } = "Individual Payment Voucher for Payment to be made on account of Resettlement Allowances under Resettlement Action Plan of 765kV Islamabad West Grid Station";

        [MaxLength(100)]
        public string? ProjectInfo { get; set; } = "Data Transmission Line Project - 765kV Islamabad West Grid Station";

        // Approval information - editable
        [MaxLength(500)]
        public string? ApprovalInfo1 { get; set; } = "Approved by BOD NTDC vide Company Secretary Notification No. NTDC/CS/3098-4000 dated 27.03.2023.";

        [MaxLength(500)]
        public string? ApprovalInfo2 { get; set; } = "Approval of RAP by the World Bank vide email dated 04.02.2022.";

        [MaxLength(500)]
        public string? ApprovalInfo3 { get; set; } = "Committee constituted by the GM PUN NTDC vide CERP/DPM/JDTLB/2014/7 dated 13.02.2023 for payments/disturbement of RAP Allowances.";

        // Location details - editable
        [MaxLength(100)]
        public string? Tehsil { get; set; } = "Ealeh Jang";

        [MaxLength(100)]
        public string? District { get; set; } = "Attock";

        // Signature fields - editable
        [MaxLength(100)]
        public string? PreparedBy { get; set; }

        [MaxLength(100)]
        public string? CheckedBy { get; set; }

        [MaxLength(100)]
        public string? ApprovedBy { get; set; }

        [MaxLength(100)]
        public string? AuthorizedBy { get; set; }

        // Navigation property for related payments
        public ICollection<AllowancePayment>? AllowancePayments { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Computed property for display
        [NotMapped]
        public string DisplayName => $"{VoucherNumber} - {Project?.Name} - {TotalAmount:C}";

        // Method to update totals
        public void UpdateTotals()
        {
            if (AllowancePayments != null)
            {
                TotalPersons = AllowancePayments.Count(ap => !ap.IsDeleted);
                TotalAmount = AllowancePayments.Where(ap => !ap.IsDeleted).Sum(ap => ap.Amount);
            }
        }
    }

    public class VoucherFilter
    {
        public int ProjectId { get; set; }
        public List<int> SelectedPersonIds { get; set; } = new();
        public int? AllowanceTypeId { get; set; }
        public string VoucherType { get; set; } = "individual";
        public DateTime VoucherDate { get; set; } = DateTime.Today;
        public string? EditMode { get; set; } // "create", "edit", "preview"
    }

    public class VoucherData
    {
        public List<VoucherPerson> Persons { get; set; } = new();
        public Project? Project { get; set; }
        public AllowanceType? AllowanceType { get; set; }
        public VoucherFilter Filter { get; set; } = new();
        public Voucher? ExistingVoucher { get; set; }
    }

    public class VoucherPerson
    {
        public int PersonId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? FatherName { get; set; }
        public string? GovernmentId { get; set; }
        public string? RegisterNo { get; set; }
        public string? ItemNo { get; set; }
        public string KhasraNo { get; set; } = string.Empty;
        public decimal? LandArea { get; set; }
        public string? LandLocation { get; set; }
        public string? PropertyType { get; set; }
        public Community? Community { get; set; }

        // ADD THESE LOCATION PROPERTIES:
        [MaxLength(100)]
        public string? Tehsil { get; set; }

        [MaxLength(100)]
        public string? District { get; set; }

        [MaxLength(100)]
        public string? Village { get; set; }

        [MaxLength(100)]
        public string? Mauza { get; set; }

        [MaxLength(100)]
        public string? PatwariCircle { get; set; }

        // Voucher-specific fields - ALL EDITABLE
        public int AllowanceTypeId { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(100)]
        public string? ChequeNumber { get; set; }

        public DateTime? ChequeDate { get; set; }

        [MaxLength(50)]
        public string PaymentMethod { get; set; } = "Cheque";

        [MaxLength(500)]
        public string? Remarks { get; set; }

        // Additional editable fields for voucher display
        [MaxLength(50)]
        public string? RegisterItemNo { get; set; }

        [MaxLength(100)]
        public string? AffectedLandStructure { get; set; } = "Land";

        [MaxLength(100)]
        public string? RapAllowanceDetail { get; set; }

        // For editing existing payments
        public int? PaymentId { get; set; }
        public bool IsSelected { get; set; } = true;
    }

    public class VoucherSaveRequest
    {
        [Required]
        public int ProjectId { get; set; }

        [Required]
        public int AllowanceTypeId { get; set; }

        [Required]
        public List<VoucherPerson> Persons { get; set; } = new();

        [Required]
        public DateTime VoucherDate { get; set; }

        [MaxLength(500)]
        public string? GeneralRemarks { get; set; }

        // For editing existing vouchers
        public int? VoucherId { get; set; }
        public string? EditMode { get; set; } = "create";

        // Header fields
        [MaxLength(100)]
        public string? CompanyName { get; set; }

        [MaxLength(200)]
        public string? VoucherTitle { get; set; }

        [MaxLength(100)]
        public string? ProjectInfo { get; set; }

        [MaxLength(500)]
        public string? ApprovalInfo1 { get; set; }

        [MaxLength(500)]
        public string? ApprovalInfo2 { get; set; }

        [MaxLength(500)]
        public string? ApprovalInfo3 { get; set; }

        [MaxLength(100)]
        public string? Tehsil { get; set; }

        [MaxLength(100)]
        public string? District { get; set; }

        // Signature fields
        [MaxLength(100)]
        public string? PreparedBy { get; set; }

        [MaxLength(100)]
        public string? CheckedBy { get; set; }

        [MaxLength(100)]
        public string? ApprovedBy { get; set; }

        [MaxLength(100)]
        public string? AuthorizedBy { get; set; }
    }

    public class VoucherPreviewModel
    {
        public VoucherData VoucherData { get; set; } = new();
        public List<AllowanceType> AllowanceTypes { get; set; } = new();
        public Voucher? Voucher { get; set; }
        public bool IsEditMode { get; set; }
        public string? EditAction { get; set; } // "create", "edit", "view"
    }

    public class EditableVoucherModel
    {
        public int? VoucherId { get; set; }

        [Required]
        public int ProjectId { get; set; }

        [Required]
        public int AllowanceTypeId { get; set; }

        [Required]
        public DateTime VoucherDate { get; set; } = DateTime.Today;

        [Required]
        public string VoucherType { get; set; } = "Individual";

        [Required]
        public List<EditableVoucherPerson> Persons { get; set; } = new();

        [MaxLength(500)]
        public string? GeneralRemarks { get; set; }

        // Header fields
        [MaxLength(100)]
        public string CompanyName { get; set; } = "National Grid Company (NGC) of Pakistan Limited (Formerly NTDC)";

        [MaxLength(200)]
        public string VoucherTitle { get; set; } = "Individual Payment Voucher for Payment to be made on account of Resettlement Allowances under Resettlement Action Plan of 765kV Islamabad West Grid Station";

        [MaxLength(100)]
        public string ProjectInfo { get; set; } = "Data Transmission Line Project - 765kV Islamabad West Grid Station";

        [MaxLength(500)]
        public string ApprovalInfo1 { get; set; } = "Approved by BOD NTDC vide Company Secretary Notification No. NTDC/CS/3098-4000 dated 27.03.2023.";

        [MaxLength(500)]
        public string ApprovalInfo2 { get; set; } = "Approval of RAP by the World Bank vide email dated 04.02.2022.";

        [MaxLength(500)]
        public string ApprovalInfo3 { get; set; } = "Committee constituted by the GM PUN NTDC vide CERP/DPM/JDTLB/2014/7 dated 13.02.2023 for payments/disturbement of RAP Allowances.";

        [MaxLength(100)]
        public string Tehsil { get; set; } = "Ealeh Jang";

        [MaxLength(100)]
        public string District { get; set; } = "Attock";

        // Signature fields
        [MaxLength(100)]
        public string? PreparedBy { get; set; }

        [MaxLength(100)]
        public string? CheckedBy { get; set; }

        [MaxLength(100)]
        public string? ApprovedBy { get; set; }

        [MaxLength(100)]
        public string? AuthorizedBy { get; set; }

        // Computed properties
        [NotMapped]
        public decimal TotalAmount => Persons.Where(p => p.IsSelected).Sum(p => p.Amount);

        [NotMapped]
        public int TotalPersons => Persons.Count(p => p.IsSelected);
    }

    public class EditableVoucherPerson
    {
        public int PersonId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? FatherName { get; set; }
        public string? GovernmentId { get; set; }
        public string? RegisterNo { get; set; }
        public string? ItemNo { get; set; }
        public string KhasraNo { get; set; } = string.Empty;
        public decimal? LandArea { get; set; }
        public string? LandLocation { get; set; }
        public string? PropertyType { get; set; }
        public Community? Community { get; set; }

        // ADD THESE LOCATION PROPERTIES:
        [MaxLength(100)]
        public string? Tehsil { get; set; }

        [MaxLength(100)]
        public string? District { get; set; }

        [MaxLength(100)]
        public string? Village { get; set; }

        [MaxLength(100)]
        public string? Mauza { get; set; }

        [MaxLength(100)]
        public string? PatwariCircle { get; set; }

        // ALL EDITABLE FIELDS
        public bool IsSelected { get; set; } = true;

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(100)]
        public string? ChequeNumber { get; set; }

        public DateTime? ChequeDate { get; set; } = DateTime.Today;

        [MaxLength(50)]
        [Required(ErrorMessage = "Payment method is required")]
        public string PaymentMethod { get; set; } = "Cheque";

        [MaxLength(500)]
        public string? Remarks { get; set; }

        [MaxLength(50)]
        public string? RegisterItemNo { get; set; }

        [MaxLength(100)]
        public string? AffectedLandStructure { get; set; } = "Land";

        [MaxLength(100)]
        public string? RapAllowanceDetail { get; set; }

        // For existing payments
        public int? PaymentId { get; set; }
        public int AllowanceTypeId { get; set; }
    }

    public class UpdateVoucherPersonRequest
    {
        [Required]
        public int PaymentId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [MaxLength(100)]
        public string? ChequeNumber { get; set; }

        public DateTime? ChequeDate { get; set; }

        [MaxLength(50)]
        [Required]
        public string PaymentMethod { get; set; } = "Cheque";

        [MaxLength(500)]
        public string? Remarks { get; set; }

        [MaxLength(50)]
        public string? RegisterItemNo { get; set; }

        [MaxLength(100)]
        public string? AffectedLandStructure { get; set; }

        [MaxLength(100)]
        public string? RapAllowanceDetail { get; set; }
    }

    public class VoucherEditRequest
    {
        public int VoucherId { get; set; }
        public EditableVoucherModel VoucherData { get; set; } = new();
        public string Action { get; set; } = "save"; // save, preview, print
    }

    public class VoucherBulkUpdateRequest
    {
        public List<int> PersonIds { get; set; } = new();
        public decimal? Amount { get; set; }
        public string? ChequeNumber { get; set; }
        public DateTime? ChequeDate { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Remarks { get; set; }
        public string UpdateField { get; set; } = string.Empty; // "amount", "cheque", "remarks", etc.
    }
}