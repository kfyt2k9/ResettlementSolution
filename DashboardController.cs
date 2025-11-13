using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "ViewerOrAdmin")]
    public class DashboardController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(ResettlementDbContext db, ILogger<DashboardController> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                _logger.LogInformation("Loading dashboard data...");

                var dashboardData = new DashboardViewModel();

                // Basic counts with error handling
                dashboardData.TotalProjects = await _db.Projects.CountAsync();
                dashboardData.TotalCommunities = await _db.Communities.CountAsync();
                dashboardData.TotalAffectedPeople = await _db.AffectedPeople.CountAsync();
                dashboardData.TotalLandOwners = await _db.ProjectLandOwners.CountAsync();

                _logger.LogInformation("Basic counts loaded: {Projects} projects, {Communities} communities, {People} people, {LandOwners} land owners",
                    dashboardData.TotalProjects, dashboardData.TotalCommunities, dashboardData.TotalAffectedPeople, dashboardData.TotalLandOwners);

                // Allowance payments summary
                var allowancePayments = await _db.AllowancePayments
                    .Include(ap => ap.PaymentStatus)
                    .Where(ap => !ap.IsDeleted)
                    .ToListAsync();

                dashboardData.PaidAllowanceAmount = allowancePayments
                    .Where(ap => ap.PaymentStatus?.Name == "Paid")
                    .Sum(ap => ap.Amount);

                dashboardData.PendingAllowanceAmount = allowancePayments
                    .Where(ap => ap.PaymentStatus?.Name == "Pending")
                    .Sum(ap => ap.Amount);

                dashboardData.ApprovedAllowanceAmount = allowancePayments
                    .Where(ap => ap.PaymentStatus?.Name == "Approved")
                    .Sum(ap => ap.Amount);

                dashboardData.TotalAllowanceAmount = allowancePayments.Sum(ap => ap.Amount);

                _logger.LogInformation("Allowance payments calculated: Total: {Total}, Paid: {Paid}, Pending: {Pending}, Approved: {Approved}",
                    dashboardData.TotalAllowanceAmount, dashboardData.PaidAllowanceAmount,
                    dashboardData.PendingAllowanceAmount, dashboardData.ApprovedAllowanceAmount);

                // LAND PAYMENTS SUMMARY
                var landOwners = await _db.ProjectLandOwners
                    .Include(lo => lo.PaymentStatus)
                    .ToListAsync();

                dashboardData.TotalLandAmount = landOwners.Sum(lo => lo.LandValue);
                dashboardData.PaidLandAmount = landOwners.Sum(lo => lo.PaidAmount);
                dashboardData.PendingLandAmount = landOwners.Sum(lo => lo.RemainingAmount);

                _logger.LogInformation("Land payments calculated: Total Value: {Total}, Actually Paid: {Paid}, Remaining: {Pending}",
                    dashboardData.TotalLandAmount, dashboardData.PaidLandAmount, dashboardData.PendingLandAmount);

                // Calculate percentages with safety checks
                dashboardData.AllowancePaymentPercentage = dashboardData.TotalAllowanceAmount > 0
                    ? (dashboardData.PaidAllowanceAmount / dashboardData.TotalAllowanceAmount) * 100
                    : 0;

                dashboardData.LandPaymentPercentage = dashboardData.TotalLandAmount > 0
                    ? (dashboardData.PaidLandAmount / dashboardData.TotalLandAmount) * 100
                    : 0;

                _logger.LogInformation("Payment percentages calculated: Allowance: {AllowancePercent}%, Land: {LandPercent}%",
                    dashboardData.AllowancePaymentPercentage, dashboardData.LandPaymentPercentage);

                // Recent payments (last 10) - Include both allowance and land payments
                var recentAllowancePayments = await _db.AllowancePayments
                    .Include(ap => ap.Person)
                    .Include(ap => ap.AllowanceType)
                    .Include(ap => ap.PaymentStatus)
                    .Include(ap => ap.Project)
                    .Where(ap => !ap.IsDeleted)
                    .OrderByDescending(ap => ap.CreatedAt)
                    .Take(5)
                    .Select(ap => new RecentPaymentViewModel
                    {
                        PaymentId = ap.PaymentId,
                        PersonName = ap.Person!.FullName,
                        PaymentType = ap.AllowanceType!.Name,
                        Amount = ap.Amount,
                        Status = ap.PaymentStatus!.Name,
                        PaymentDate = ap.PaymentDate,
                        ProjectName = ap.Project!.Name,
                        CreatedAt = ap.CreatedAt,
                        PaymentCategory = "Allowance"
                    })
                    .ToListAsync();

                var recentLandPayments = await _db.ProjectLandOwners
                    .Include(lo => lo.Project)
                    .Include(lo => lo.PaymentStatus)
                    .Where(lo => lo.PaidAmount > 0)
                    .OrderByDescending(lo => lo.CreatedAt)
                    .Take(5)
                    .Select(lo => new RecentPaymentViewModel
                    {
                        PaymentId = lo.LandOwnerId,
                        PersonName = lo.FullName,
                        PaymentType = "Land Compensation",
                        Amount = lo.PaidAmount,
                        Status = lo.PaymentStatus!.Name,
                        PaymentDate = lo.CreatedAt,
                        ProjectName = lo.Project!.Name,
                        CreatedAt = lo.CreatedAt,
                        PaymentCategory = "Land"
                    })
                    .ToListAsync();

                // Combine and take top 10 most recent
                dashboardData.RecentPayments = recentAllowancePayments
                    .Concat(recentLandPayments)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(10)
                    .ToList();

                _logger.LogInformation("Loaded {Count} recent payments", dashboardData.RecentPayments.Count);

                // Project-wise statistics
                var projects = await _db.Projects
                    .Include(p => p.Communities!)
                    .Include(p => p.LandOwners!)
                    .ToListAsync();

                dashboardData.ProjectStats = new List<ProjectStatViewModel>();

                foreach (var project in projects)
                {
                    try
                    {
                        var communitiesCount = project.Communities?.Count ?? 0;

                        var peopleCount = await _db.AffectedPeople
                            .Where(p => p.ProjectId == project.ProjectId)
                            .CountAsync();

                        var landOwnersCount = project.LandOwners?.Count ?? 0;

                        // Allowance payments for this project
                        var projectAllowancePayments = await _db.AllowancePayments
                            .Where(ap => ap.ProjectId == project.ProjectId && !ap.IsDeleted)
                            .ToListAsync();

                        var paidAllowanceAmount = projectAllowancePayments
                            .Where(ap => ap.PaymentStatus?.Name == "Paid")
                            .Sum(ap => ap.Amount);

                        var totalAllowanceAmount = projectAllowancePayments.Sum(ap => ap.Amount);

                        // Land payments for this project
                        var projectLandValue = project.LandOwners?.Sum(lo => lo.LandValue) ?? 0;
                        var projectPaidLandAmount = project.LandOwners?.Sum(lo => lo.PaidAmount) ?? 0;

                        var projectStat = new ProjectStatViewModel
                        {
                            ProjectId = project.ProjectId,
                            ProjectName = project.Name ?? "Unnamed Project",
                            TotalCommunities = communitiesCount,
                            TotalAffectedPeople = peopleCount,
                            TotalLandOwners = landOwnersCount,
                            TotalAllowanceAmount = totalAllowanceAmount,
                            PaidAllowanceAmount = paidAllowanceAmount,
                            AllowanceCompletionPercentage = totalAllowanceAmount > 0 ? (paidAllowanceAmount / totalAllowanceAmount) * 100 : 0,
                            TotalLandValue = projectLandValue,
                            PaidLandAmount = projectPaidLandAmount,
                            LandCompletionPercentage = projectLandValue > 0 ? (projectPaidLandAmount / projectLandValue) * 100 : 0,
                            OverallCompletionPercentage = (totalAllowanceAmount + projectLandValue) > 0
                                ? ((paidAllowanceAmount + projectPaidLandAmount) / (totalAllowanceAmount + projectLandValue)) * 100
                                : 0
                        };

                        dashboardData.ProjectStats.Add(projectStat);

                        _logger.LogInformation("Project stats for {Project}: {Communities} communities, {People} people, {LandOwners} land owners, Allowance: {AllowancePaid}/{AllowanceTotal}, Land: {LandPaid}/{LandTotal}",
                            project.Name, communitiesCount, peopleCount, landOwnersCount,
                            paidAllowanceAmount, totalAllowanceAmount, projectPaidLandAmount, projectLandValue);
                    }
                    catch (Exception projectEx)
                    {
                        _logger.LogWarning(projectEx, "Error loading stats for project {ProjectId}", project.ProjectId);
                    }
                }

                // Overall completion statistics
                dashboardData.TotalEstimatedCost = dashboardData.TotalAllowanceAmount + dashboardData.TotalLandAmount;
                dashboardData.TotalPaidAmount = dashboardData.PaidAllowanceAmount + dashboardData.PaidLandAmount;
                dashboardData.TotalPendingAmount = dashboardData.PendingAllowanceAmount + dashboardData.PendingLandAmount;
                dashboardData.TotalCompletionPercentage = dashboardData.TotalEstimatedCost > 0
                    ? (dashboardData.TotalPaidAmount / dashboardData.TotalEstimatedCost) * 100
                    : 0;

                // Additional statistics
                dashboardData.AveragePeoplePerCommunity = dashboardData.TotalCommunities > 0
                    ? (decimal)dashboardData.TotalAffectedPeople / dashboardData.TotalCommunities
                    : 0;

                dashboardData.AverageLandValuePerOwner = dashboardData.TotalLandOwners > 0
                    ? dashboardData.TotalLandAmount / dashboardData.TotalLandOwners
                    : 0;

                _logger.LogInformation("Dashboard data loaded successfully. Overall completion: {Completion}%",
                    dashboardData.TotalCompletionPercentage);

                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard data");
                return View(new DashboardViewModel());
            }
        }

        public async Task<IActionResult> ProjectDetails(int projectId)
        {
            try
            {
                var project = await _db.Projects
                    .Include(p => p.Communities!)
                    .Include(p => p.LandOwners!)
                    .FirstOrDefaultAsync(p => p.ProjectId == projectId);

                if (project == null) return NotFound();
                return View(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading project details for project {ProjectId}", projectId);
                return RedirectToAction(nameof(Index));
            }
        }
    }

    public class DashboardViewModel
    {
        public int TotalProjects { get; set; }
        public int TotalCommunities { get; set; }
        public int TotalAffectedPeople { get; set; }
        public int TotalLandOwners { get; set; }

        // Allowance Payments
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAllowanceAmount { get; set; }
        public decimal PendingAllowanceAmount { get; set; }
        public decimal ApprovedAllowanceAmount { get; set; }
        public decimal AllowancePaymentPercentage { get; set; }

        // Land Payments
        public decimal TotalLandAmount { get; set; }
        public decimal PaidLandAmount { get; set; }
        public decimal PendingLandAmount { get; set; }
        public decimal LandPaymentPercentage { get; set; }

        // Overall Statistics
        public decimal TotalEstimatedCost { get; set; }
        public decimal TotalPaidAmount { get; set; }
        public decimal TotalPendingAmount { get; set; }
        public decimal TotalCompletionPercentage { get; set; }

        // Additional Statistics
        public decimal AveragePeoplePerCommunity { get; set; }
        public decimal AverageLandValuePerOwner { get; set; }

        public List<RecentPaymentViewModel> RecentPayments { get; set; } = new();
        public List<ProjectStatViewModel> ProjectStats { get; set; } = new();
    }

    public class RecentPaymentViewModel
    {
        public int PaymentId { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? PaymentDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string PaymentCategory { get; set; } = string.Empty; // "Allowance" or "Land"
    }

    public class ProjectStatViewModel
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int TotalCommunities { get; set; }
        public int TotalAffectedPeople { get; set; }
        public int TotalLandOwners { get; set; }
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAllowanceAmount { get; set; }
        public decimal AllowanceCompletionPercentage { get; set; }
        public decimal TotalLandValue { get; set; }
        public decimal PaidLandAmount { get; set; }
        public decimal LandCompletionPercentage { get; set; }
        public decimal OverallCompletionPercentage { get; set; }
    }
}