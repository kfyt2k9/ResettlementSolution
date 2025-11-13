using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using System.Data;

namespace ResettlementSolution.Services
{
    public class ReportingService : IReportingService
    {
        private readonly ResettlementDbContext _db;
        private readonly IExcelService _excelService;
        private readonly ILogger<ReportingService> _logger;

        public ReportingService(ResettlementDbContext db, IExcelService excelService, ILogger<ReportingService> logger)
        {
            _db = db;
            _excelService = excelService;
            _logger = logger;
        }

        public async Task<ReportData> GenerateAffectedPeopleReportAsync(ReportFilter filter)
        {
            try
            {
                var query = _db.AffectedPeople
                    .Include(p => p.Community)
                    .Include(p => p.Project)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.PaymentStatus)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.AllowanceType)
                    .AsQueryable();

                // Apply filters
                if (filter.ProjectId.HasValue)
                {
                    query = query.Where(p => p.ProjectId == filter.ProjectId.Value);
                }

                if (filter.CommunityId.HasValue)
                {
                    query = query.Where(p => p.CommunityId == filter.CommunityId.Value);
                }

                if (!string.IsNullOrEmpty(filter.PropertyType))
                {
                    query = query.Where(p => p.PropertyType == filter.PropertyType);
                }

                if (filter.HasAllowances.HasValue)
                {
                    if (filter.HasAllowances.Value)
                    {
                        query = query.Where(p => p.AllowancePayments!.Any());
                    }
                    else
                    {
                        query = query.Where(p => !p.AllowancePayments!.Any());
                    }
                }

                var affectedPeople = await query.OrderBy(p => p.FullName).ToListAsync();

                // Calculate statistics
                var peopleWithLandArea = affectedPeople.Where(p => p.LandArea.HasValue).ToList();
                var averageLandArea = peopleWithLandArea.Any() ? peopleWithLandArea.Average(p => p.LandArea!.Value) : 0;

                var statistics = new ReportStatistics
                {
                    TotalPeople = affectedPeople.Count,
                    TotalCommunities = affectedPeople.Select(p => p.CommunityId).Distinct().Count(),
                    TotalAllowanceAmount = affectedPeople.Sum(p => p.TotalAllowances),
                    PaidAmount = affectedPeople.Sum(p => p.PaidAmount),
                    AverageLandArea = averageLandArea
                };

                // Calculate community breakdown
                var communityBreakdown = affectedPeople
                    .GroupBy(p => new { p.CommunityId, CommunityName = p.Community != null ? p.Community.Name : "Unknown" })
                    .Select(g => new CommunityBreakdown
                    {
                        CommunityName = g.Key.CommunityName,
                        PeopleCount = g.Count(),
                        TotalAllowances = g.Sum(p => p.TotalAllowances),
                        AverageLandArea = g.Where(p => p.LandArea.HasValue).Average(p => p.LandArea ?? 0)
                    })
                    .ToList();

                return new ReportData
                {
                    AffectedPeople = affectedPeople,
                    Statistics = statistics,
                    CommunityBreakdown = communityBreakdown
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating affected people report");
                throw;
            }
        }

        public async Task<MemoryStream> GenerateAffectedPeopleExcelAsync(ReportFilter filter)
        {
            try
            {
                var reportData = await GenerateAffectedPeopleReportAsync(filter);
                return await _excelService.GenerateAffectedPeopleReportAsync(reportData.AffectedPeople);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating affected people Excel report");
                throw;
            }
        }

        public async Task<MemoryStream> GenerateAllowancePaymentsExcelAsync(ReportFilter filter)
        {
            try
            {
                var payments = await GetAllowancePaymentsAsync(filter);
                return await _excelService.GenerateAllowancePaymentsReportAsync(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating allowance payments Excel report");
                throw;
            }
        }

        public async Task<MemoryStream> GenerateComprehensiveReportAsync(ReportFilter filter)
        {
            try
            {
                var reportData = await GenerateAffectedPeopleReportAsync(filter);
                return await _excelService.GenerateComprehensiveReportAsync(reportData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating comprehensive report");
                throw;
            }
        }

        public async Task<byte[]> GenerateCustomReportAsync<T>(IEnumerable<T> data, string worksheetName = "Report")
        {
            try
            {
                // Explicitly specify the type parameter T
                return await _excelService.GenerateExcelReportAsync<T>(data, worksheetName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating custom report");
                throw;
            }
        }

        public async Task<byte[]> GenerateDataTableReportAsync(DataTable dataTable, string worksheetName = "Data")
        {
            try
            {
                return await _excelService.GenerateExcelFromDataTableAsync(dataTable, worksheetName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating DataTable report");
                throw;
            }
        }

        public async Task<ProjectStatistics> GetProjectStatisticsAsync(int projectId)
        {
            try
            {
                var project = await _db.Projects
                    .Include(p => p.Communities!)
                        .ThenInclude(c => c.AffectedPeople)
                    .Include(p => p.AllowanceTypes!)
                        .ThenInclude(at => at.AllowancePayments)
                    .FirstOrDefaultAsync(p => p.ProjectId == projectId);

                if (project == null)
                {
                    throw new ArgumentException($"Project with ID {projectId} not found");
                }

                var affectedPeople = project.Communities?
                    .SelectMany(c => c.AffectedPeople ?? new List<AffectedPerson>())
                    .ToList() ?? new List<AffectedPerson>();

                var totalAllowancePayments = project.AllowanceTypes?
                    .SelectMany(at => at.AllowancePayments ?? new List<AllowancePayment>())
                    .ToList() ?? new List<AllowancePayment>();

                return new ProjectStatistics
                {
                    ProjectId = projectId,
                    ProjectName = project.Name,
                    TotalCommunities = project.Communities?.Count ?? 0,
                    TotalAffectedPeople = affectedPeople.Count,
                    TotalLandArea = affectedPeople.Where(p => p.LandArea.HasValue).Sum(p => p.LandArea!.Value),
                    TotalAllowanceAmount = totalAllowancePayments.Sum(ap => ap.Amount),
                    PaidAmount = totalAllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Paid").Sum(ap => ap.Amount),
                    PendingAmount = totalAllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Pending").Sum(ap => ap.Amount)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting project statistics for project {ProjectId}", projectId);
                throw;
            }
        }

        public async Task<List<CommunityStatistics>> GetCommunityStatisticsAsync(int projectId)
        {
            try
            {
                var communities = await _db.Communities
                    .Include(c => c.AffectedPeople!)
                        .ThenInclude(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.PaymentStatus)
                    .Where(c => c.ProjectId == projectId)
                    .ToListAsync();

                var statistics = new List<CommunityStatistics>();

                foreach (var community in communities)
                {
                    var affectedPeople = community.AffectedPeople?.ToList() ?? new List<AffectedPerson>();
                    var totalAllowancePayments = affectedPeople
                        .SelectMany(p => p.AllowancePayments ?? new List<AllowancePayment>())
                        .ToList();

                    statistics.Add(new CommunityStatistics
                    {
                        CommunityId = community.CommunityId,
                        CommunityName = community.Name,
                        TotalPeople = affectedPeople.Count,
                        TotalLandArea = affectedPeople.Where(p => p.LandArea.HasValue).Sum(p => p.LandArea!.Value),
                        TotalAllowanceAmount = totalAllowancePayments.Sum(ap => ap.Amount),
                        PaidAmount = totalAllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Paid").Sum(ap => ap.Amount),
                        PendingAmount = totalAllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Pending").Sum(ap => ap.Amount),
                        AverageLandArea = affectedPeople.Where(p => p.LandArea.HasValue).Average(p => p.LandArea ?? 0)
                    });
                }

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting community statistics for project {ProjectId}", projectId);
                throw;
            }
        }

        public async Task<List<PaymentTrend>> GetPaymentTrendsAsync(int projectId, DateTime startDate, DateTime endDate)
        {
            try
            {
                var payments = await _db.AllowancePayments
                    .Include(ap => ap.AllowanceType)
                    .Include(ap => ap.PaymentStatus)
                    .Where(ap => ap.ProjectId == projectId &&
                                 ap.PaymentDate >= startDate &&
                                 ap.PaymentDate <= endDate)
                    .OrderBy(ap => ap.PaymentDate)
                    .ToListAsync();

                var trends = payments
                    .GroupBy(ap => new { ap.PaymentDate!.Value.Year, ap.PaymentDate.Value.Month })
                    .Select(g => new PaymentTrend
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        TotalAmount = g.Sum(ap => ap.Amount),
                        PaymentCount = g.Count(),
                        AverageAmount = g.Average(ap => ap.Amount)
                    })
                    .ToList();

                return trends;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment trends for project {ProjectId}", projectId);
                throw;
            }
        }

        private async Task<List<AllowancePayment>> GetAllowancePaymentsAsync(ReportFilter filter)
        {
            var query = _db.AllowancePayments
                .Include(ap => ap.Person!)
                    .ThenInclude(p => p.Community)
                .Include(ap => ap.Person!)
                    .ThenInclude(p => p.Project)
                .Include(ap => ap.AllowanceType)
                .Include(ap => ap.PaymentStatus)
                .AsQueryable();

            // Apply filters
            if (filter.ProjectId.HasValue)
            {
                query = query.Where(ap => ap.ProjectId == filter.ProjectId.Value);
            }

            if (filter.CommunityId.HasValue)
            {
                query = query.Where(ap => ap.Person!.CommunityId == filter.CommunityId.Value);
            }

            return await query.OrderBy(ap => ap.Person!.FullName).ToListAsync();
        }
    }

    public class ProjectStatistics
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int TotalCommunities { get; set; }
        public int TotalAffectedPeople { get; set; }
        public decimal TotalLandArea { get; set; }
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
    }

    public class CommunityStatistics
    {
        public int CommunityId { get; set; }
        public string CommunityName { get; set; } = string.Empty;
        public int TotalPeople { get; set; }
        public decimal TotalLandArea { get; set; }
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AverageLandArea { get; set; }
    }

    public class PaymentTrend
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal TotalAmount { get; set; }
        public int PaymentCount { get; set; }
        public decimal AverageAmount { get; set; }
    }
}