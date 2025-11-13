namespace ResettlementSolution.Models
{
    public class AuditLog
    {
        public long AuditLogId { get; set; }
        public string EntityType { get; set; } = null!;
        public string? EntityId { get; set; }
        public string Action { get; set; } = null!;
        public string? PerformedBy { get; set; }
        public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; } // Add this property
    }
}