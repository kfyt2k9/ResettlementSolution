using ResettlementSolution.Models;

namespace ResettlementSolution.Services
{
    public interface IAuditService
    {
        Task LogAsync(string entityType, string entityId, string action, object? details, string? performedBy, string? ipAddress = null);
    }
}