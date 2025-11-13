using Newtonsoft.Json;
using ResettlementSolution.Data;
using ResettlementSolution.Models;

namespace ResettlementSolution.Services
{
    public class AuditService : IAuditService
    {
        private readonly ResettlementDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditService(ResettlementDbContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(string entityType, string entityId, string action, object? details, string? performedBy, string? ipAddress = null)
        {
            try
            {
                // Get IP address from HTTP context if not provided
                ipAddress ??= GetClientIpAddress();

                // Get current user if performedBy is not provided
                performedBy ??= _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "System";

                var log = new AuditLog
                {
                    EntityType = entityType,
                    EntityId = entityId,
                    Action = action,
                    PerformedBy = performedBy,
                    PerformedAt = DateTime.UtcNow,
                    IpAddress = ipAddress,
                    Details = details == null ? null : JsonConvert.SerializeObject(details, Formatting.Indented)
                };

                _db.AuditLogs.Add(log);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Use proper logging here
                Console.WriteLine($"Audit logging failed: {ex.Message}");
                // Consider using ILogger instead of Console.WriteLine
            }
        }

        private string? GetClientIpAddress()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return null;

            // Check for forwarded headers (behind proxy/load balancer)
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',').FirstOrDefault()?.Trim();
            }

            // Fall back to remote IP address
            return httpContext.Connection.RemoteIpAddress?.ToString();
        }
    }
}