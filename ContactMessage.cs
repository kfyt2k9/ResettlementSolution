using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResettlementSolution.Models
{
    public class ContactMessage
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.MultilineText)]
        public string Message { get; set; } = string.Empty;

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(20)]
        public string Status { get; set; } = "New"; // New, Read, Replied, Archived

        [MaxLength(20)]
        public string Priority { get; set; } = "Normal"; // Low, Normal, High, Urgent

        public bool IsRead { get; set; } = false;
        public DateTime? ReadAt { get; set; }
        public string? AdminNotes { get; set; }
        public string? Response { get; set; }
        public DateTime? RespondedAt { get; set; }

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}";

        [NotMapped]
        public string TimeAgo => GetTimeAgo();

        private string GetTimeAgo()
        {
            var timeSpan = DateTime.UtcNow - SubmittedAt;
            return timeSpan.TotalSeconds < 60 ? "Just now" :
                   timeSpan.TotalMinutes < 60 ? $"{(int)timeSpan.TotalMinutes}m ago" :
                   timeSpan.TotalHours < 24 ? $"{(int)timeSpan.TotalHours}h ago" :
                   $"{(int)timeSpan.TotalDays}d ago";
        }
    }
}