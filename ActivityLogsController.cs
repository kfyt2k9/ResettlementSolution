using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ActivityLogsController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<ActivityLogsController> _logger;

        public ActivityLogsController(ResettlementDbContext db, ILogger<ActivityLogsController> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? entityType = null, string? action = null,
            DateTime? fromDate = null, DateTime? toDate = null, string? performedBy = null,
            string? searchTerm = null, int page = 1, int pageSize = 50)
        {
            try
            {
                var query = _db.AuditLogs
                    .OrderByDescending(a => a.PerformedAt)
                    .AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(entityType))
                {
                    query = query.Where(a => a.EntityType == entityType);
                }

                if (!string.IsNullOrEmpty(action))
                {
                    query = query.Where(a => a.Action == action);
                }

                if (!string.IsNullOrEmpty(performedBy))
                {
                    query = query.Where(a => a.PerformedBy != null && a.PerformedBy.Contains(performedBy));
                }

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(a =>
                        (a.EntityType != null && a.EntityType.Contains(searchTerm)) ||
                        (a.Action != null && a.Action.Contains(searchTerm)) ||
                        (a.PerformedBy != null && a.PerformedBy.Contains(searchTerm)) ||
                        (a.IpAddress != null && a.IpAddress.Contains(searchTerm)) ||
                        (a.Details != null && a.Details.Contains(searchTerm)) ||
                        (a.EntityId != null && a.EntityId.Contains(searchTerm))
                    );
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(a => a.PerformedAt >= fromDate.Value.Date);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(a => a.PerformedAt < toDate.Value.Date.AddDays(1));
                }

                // Get total count for pagination
                var totalCount = await query.CountAsync();

                // Apply pagination
                var logs = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Load filter options asynchronously
                await LoadFilterOptions();

                // Pagination info for view
                ViewBag.CurrentPage = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;
                ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                // Keep filter values for form
                ViewBag.CurrentEntityType = entityType;
                ViewBag.CurrentAction = action;
                ViewBag.CurrentPerformedBy = performedBy;
                ViewBag.CurrentSearchTerm = searchTerm;
                ViewBag.CurrentFromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.CurrentToDate = toDate?.ToString("yyyy-MM-dd");

                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading activity logs");
                TempData["Error"] = "Error loading activity logs. Please try again.";
                return View(new List<AuditLog>());
            }
        }

        public async Task<IActionResult> Details(long id)
        {
            try
            {
                var log = await _db.AuditLogs
                    .FirstOrDefaultAsync(a => a.AuditLogId == id);

                if (log == null)
                {
                    TempData["Error"] = "Activity log not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(log);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading log details for ID {LogId}", id);
                TempData["Error"] = "Error loading log details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportCsv(string? entityType = null, string? action = null,
            DateTime? fromDate = null, DateTime? toDate = null, string? performedBy = null, string? searchTerm = null)
        {
            try
            {
                var query = _db.AuditLogs
                    .OrderByDescending(a => a.PerformedAt)
                    .AsQueryable();

                // Apply the same filters as Index
                if (!string.IsNullOrEmpty(entityType))
                    query = query.Where(a => a.EntityType == entityType);
                if (!string.IsNullOrEmpty(action))
                    query = query.Where(a => a.Action == action);
                if (!string.IsNullOrEmpty(performedBy))
                    query = query.Where(a => a.PerformedBy != null && a.PerformedBy.Contains(performedBy));
                if (!string.IsNullOrEmpty(searchTerm))
                    query = query.Where(a =>
                        (a.EntityType != null && a.EntityType.Contains(searchTerm)) ||
                        (a.Action != null && a.Action.Contains(searchTerm)) ||
                        (a.PerformedBy != null && a.PerformedBy.Contains(searchTerm)) ||
                        (a.Details != null && a.Details.Contains(searchTerm))
                    );
                if (fromDate.HasValue)
                    query = query.Where(a => a.PerformedAt >= fromDate.Value.Date);
                if (toDate.HasValue)
                    query = query.Where(a => a.PerformedAt < toDate.Value.Date.AddDays(1));

                var logs = await query.Take(10000).ToListAsync(); // Limit for export

                var csv = new System.Text.StringBuilder();
                csv.AppendLine("Timestamp,Action,EntityType,EntityID,PerformedBy,IPAddress,Details");

                foreach (var log in logs)
                {
                    var details = log.Details?.Replace("\"", "\"\"") ?? ""; // Escape quotes for CSV
                    var entityId = log.EntityId?.Replace("\"", "\"\"") ?? "";
                    csv.AppendLine($"\"{log.PerformedAt:yyyy-MM-dd HH:mm:ss}\",\"{log.Action}\",\"{log.EntityType}\",\"{entityId}\",\"{log.PerformedBy ?? "System"}\",\"{log.IpAddress ?? "N/A"}\",\"{details}\"");
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
                return File(bytes, "text/csv", $"activity-logs-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting activity logs to CSV");
                TempData["Error"] = "Error exporting activity logs.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> ClearOldLogs(int daysToKeep = 90)
        {
            try
            {
                if (daysToKeep < 30) // Prevent deleting too recent logs
                {
                    TempData["Error"] = "Cannot delete logs less than 30 days old.";
                    return RedirectToAction(nameof(Index));
                }

                var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
                var oldLogs = await _db.AuditLogs
                    .Where(a => a.PerformedAt < cutoffDate)
                    .ToListAsync();

                if (!oldLogs.Any())
                {
                    TempData["Info"] = "No old logs found to delete.";
                    return RedirectToAction(nameof(Index));
                }

                _db.AuditLogs.RemoveRange(oldLogs);
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Successfully deleted {oldLogs.Count} logs older than {daysToKeep} days.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing old activity logs");
                TempData["Error"] = "Error clearing old activity logs.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Statistics()
        {
            try
            {
                var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);

                var stats = new ActivityLogStatistics
                {
                    TotalLogs = await _db.AuditLogs.CountAsync(),
                    LogsLast30Days = await _db.AuditLogs.CountAsync(a => a.PerformedAt >= thirtyDaysAgo),

                    TopEntities = await _db.AuditLogs
                        .Where(a => a.EntityType != null)
                        .GroupBy(a => a.EntityType)
                        .Select(g => new EntityStat { EntityType = g.Key ?? "Unknown", Count = g.Count() })
                        .OrderByDescending(s => s.Count)
                        .Take(10)
                        .ToListAsync(),

                    TopActions = await _db.AuditLogs
                        .Where(a => a.Action != null)
                        .GroupBy(a => a.Action)
                        .Select(g => new ActionStat { Action = g.Key ?? "Unknown", Count = g.Count() })
                        .OrderByDescending(s => s.Count)
                        .Take(10)
                        .ToListAsync(),

                    TopUsers = await _db.AuditLogs
                        .Where(a => a.PerformedBy != null)
                        .GroupBy(a => a.PerformedBy)
                        .Select(g => new UserStat { UserName = g.Key ?? "System", Count = g.Count() })
                        .OrderByDescending(s => s.Count)
                        .Take(10)
                        .ToListAsync(),

                    DailyActivity = await _db.AuditLogs
                        .Where(a => a.PerformedAt >= thirtyDaysAgo)
                        .GroupBy(a => a.PerformedAt.Date)
                        .Select(g => new DailyStat { Date = g.Key, Count = g.Count() })
                        .OrderBy(s => s.Date)
                        .ToListAsync()
                };

                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading activity log statistics");
                TempData["Error"] = "Error loading statistics.";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task LoadFilterOptions()
        {
            ViewBag.EntityTypes = await _db.AuditLogs
                .Where(a => a.EntityType != null)
                .Select(a => a.EntityType)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();

            ViewBag.Actions = await _db.AuditLogs
                .Where(a => a.Action != null)
                .Select(a => a.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            ViewBag.PerformedByUsers = await _db.AuditLogs
                .Where(a => a.PerformedBy != null)
                .Select(a => a.PerformedBy)
                .Distinct()
                .OrderBy(u => u)
                .ToListAsync();
        }
    }

    public class ActivityLogStatistics
    {
        public int TotalLogs { get; set; }
        public int LogsLast30Days { get; set; }
        public List<EntityStat> TopEntities { get; set; } = new();
        public List<ActionStat> TopActions { get; set; } = new();
        public List<UserStat> TopUsers { get; set; } = new();
        public List<DailyStat> DailyActivity { get; set; } = new();
    }

    public class EntityStat
    {
        public string EntityType { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class ActionStat
    {
        public string Action { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class UserStat
    {
        public string UserName { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DailyStat
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }
}