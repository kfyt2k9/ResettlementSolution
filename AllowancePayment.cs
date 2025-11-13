using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models;
public class AllowancePayment
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int PaymentId { get; set; }

    // Relationships
    [Required]
    public int PersonId { get; set; }
    public AffectedPerson? Person { get; set; }

    [Required]
    public int AllowanceTypeId { get; set; }
    public AllowanceType? AllowanceType { get; set; }

    [Required]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    // Payment details
    public decimal Amount { get; set; }
    public decimal RatePerAcre { get; set; } // New field
    public decimal TotalLandArea { get; set; } // New field
    public string Currency { get; set; } = "PKR";

    // Payment tracking
    public int PaymentStatusId { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }

    // Payment execution details
    [MaxLength(100)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }
    public DateTime? PaymentDate { get; set; }
    public DateTime? ReceivingDate { get; set; }

    [MaxLength(50)]
    public string? PaymentMethod { get; set; } // Cheque, Bank Transfer, Cash

    [MaxLength(100)]
    public string? BankName { get; set; }

    [MaxLength(100)]
    public string? TransactionReference { get; set; }

    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    // ADD THIS PROPERTY:
    // ADD THESE PROPERTIES:
    public int? VoucherId { get; set; }
    public Voucher? Voucher { get; set; }

    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
}