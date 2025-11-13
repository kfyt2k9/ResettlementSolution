using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models;
public class AllowanceType
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int AllowanceTypeId { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public decimal DefaultAmount { get; set; }

    [Required]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    // Navigation property - this should be a collection
    public ICollection<AllowancePayment>? AllowancePayments { get; set; }

    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}