using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models;
public class ResettlementPayment
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int PaymentId { get; set; }

    public int PersonId { get; set; }
    public AffectedPerson? Person { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public int PaymentStatusId { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }

    [Required, MaxLength(100)]
    public string PaymentType { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "PKR";

    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ✅ Add this property
    public bool IsDeleted { get; set; } = false;

}
