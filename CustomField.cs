using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models
{
    public class CustomField
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CustomFieldId { get; set; }

        [Required, MaxLength(100)]
        public string FieldName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string FieldType { get; set; } = "Text"; // Text, Number, Date, Dropdown

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0; // Fixed: Ensure default value

        [MaxLength(500)]
        public string? DropdownOptions { get; set; } // Comma-separated for dropdown

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
    }

    public class LandOwnerCustomValue
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CustomValueId { get; set; }

        public int LandOwnerId { get; set; }
        public ProjectLandOwner? LandOwner { get; set; }

        public int CustomFieldId { get; set; }
        public CustomField? CustomField { get; set; }

        [MaxLength(500)]
        public string? FieldValue { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}