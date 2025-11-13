using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class PaymentsController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly IAuditService _audit;

        public PaymentsController(ResettlementDbContext db, IAuditService audit)
        {
            _db = db;
            _audit = audit;
        }

        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Index(int? projectId, string? paymentType)
        {
            // Combined view of all payment types
            var viewModel = new CombinedPaymentsViewModel();

            // Allowance Payments
            var allowanceQuery = _db.AllowancePayments
                .Include(ap => ap.Person)
                .Include(ap => ap.Project)
                .Include(ap => ap.PaymentStatus)
                .Include(ap => ap.AllowanceType)
                .Where(ap => !ap.IsDeleted)
                .AsQueryable();

            if (projectId.HasValue)
            {
                allowanceQuery = allowanceQuery.Where(ap => ap.ProjectId == projectId.Value);
            }

            viewModel.AllowancePayments = await allowanceQuery
                .OrderByDescending(ap => ap.CreatedAt)
                .Take(500)
                .ToListAsync();

            // Land Owner Payments
            var landQuery = _db.ProjectLandOwners
                .Include(lo => lo.Project)
                .Include(lo => lo.PaymentStatus)
                .AsQueryable();

            if (projectId.HasValue)
            {
                landQuery = landQuery.Where(lo => lo.ProjectId == projectId.Value);
            }

            viewModel.LandPayments = await landQuery
                .OrderByDescending(lo => lo.CreatedAt)
                .Take(500)
                .ToListAsync();

            // IMPROVED STATISTICS CALCULATIONS
            viewModel.TotalAllowanceAmount = viewModel.AllowancePayments.Sum(ap => ap.Amount);
            viewModel.TotalLandAmount = viewModel.LandPayments.Sum(lo => lo.LandValue);

            // Allowance payments statistics
            viewModel.PaidAllowanceAmount = viewModel.AllowancePayments
                .Where(ap => ap.PaymentStatus?.Name == "Paid")
                .Sum(ap => ap.Amount);

            viewModel.PendingAllowanceAmount = viewModel.AllowancePayments
                .Where(ap => ap.PaymentStatus?.Name == "Pending")
                .Sum(ap => ap.Amount);

            viewModel.ApprovedAllowanceAmount = viewModel.AllowancePayments
                .Where(ap => ap.PaymentStatus?.Name == "Approved")
                .Sum(ap => ap.Amount);

            // Land payments statistics - IMPROVED CALCULATIONS
            viewModel.PaidLandAmount = viewModel.LandPayments.Sum(lo => lo.PaidAmount);
            viewModel.PendingLandAmount = viewModel.LandPayments.Sum(lo => lo.RemainingAmount);

            // Additional statistics
            viewModel.TotalAllowancePayments = viewModel.AllowancePayments.Count;
            viewModel.PaidAllowancePayments = viewModel.AllowancePayments.Count(ap => ap.PaymentStatus?.Name == "Paid");
            viewModel.TotalLandPayments = viewModel.LandPayments.Count;
            viewModel.PaidLandPayments = viewModel.LandPayments.Count(lo => lo.PaymentStatus?.Name == "Paid");

            // Completion percentages
            viewModel.AllowanceCompletionPercentage = viewModel.TotalAllowanceAmount > 0
                ? (viewModel.PaidAllowanceAmount / viewModel.TotalAllowanceAmount) * 100
                : 0;

            viewModel.LandCompletionPercentage = viewModel.TotalLandAmount > 0
                ? (viewModel.PaidLandAmount / viewModel.TotalLandAmount) * 100
                : 0;

            // Overall totals
            viewModel.TotalPayments = viewModel.TotalAllowancePayments + viewModel.TotalLandPayments;
            viewModel.TotalPaidAmount = viewModel.PaidAllowanceAmount + viewModel.PaidLandAmount;
            viewModel.TotalPendingAmount = viewModel.PendingAllowanceAmount + viewModel.PendingLandAmount;
            viewModel.TotalAmount = viewModel.TotalAllowanceAmount + viewModel.TotalLandAmount;

            ViewBag.ProjectId = projectId;
            if (projectId.HasValue)
            {
                var project = await _db.Projects.FindAsync(projectId);
                ViewBag.ProjectName = project?.Name;
            }

            // Check if user is admin for view logic
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(viewModel);
        }

        // Quick payment status update - ADMIN ONLY
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> UpdatePaymentStatus(int paymentId, string paymentType, int statusId)
        {
            try
            {
                if (paymentType == "allowance")
                {
                    var payment = await _db.AllowancePayments.FindAsync(paymentId);
                    if (payment != null)
                    {
                        payment.PaymentStatusId = statusId;
                        payment.PaymentDate = statusId == 3 ? DateTime.UtcNow : null; // 3 = Paid status
                        await _db.SaveChangesAsync();

                        await _audit.LogAsync("AllowancePayment", paymentId.ToString(), "UPDATE_STATUS",
                            new { NewStatusId = statusId }, User.Identity?.Name);
                    }
                }
                else if (paymentType == "land")
                {
                    var landOwner = await _db.ProjectLandOwners.FindAsync(paymentId);
                    if (landOwner != null)
                    {
                        landOwner.PaymentStatusId = statusId;
                        if (statusId == 3) // Paid status
                        {
                            landOwner.PaidAmount = landOwner.LandValue;
                            landOwner.RemainingAmount = 0;
                        }
                        await _db.SaveChangesAsync();

                        await _audit.LogAsync("ProjectLandOwner", paymentId.ToString(), "UPDATE_STATUS",
                            new { NewStatusId = statusId }, User.Identity?.Name);
                    }
                }

                TempData["Success"] = "Payment status updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error updating payment status: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // Export functionality - ADMIN ONLY
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> ExportCsv(int? projectId)
        {
            var viewModel = new CombinedPaymentsViewModel();

            var allowancePayments = await _db.AllowancePayments
                .Include(ap => ap.Person)
                .Include(ap => ap.Project)
                .Include(ap => ap.PaymentStatus)
                .Include(ap => ap.AllowanceType)
                .Where(ap => !ap.IsDeleted && (!projectId.HasValue || ap.ProjectId == projectId.Value))
                .OrderByDescending(ap => ap.CreatedAt)
                .ToListAsync();

            var landPayments = await _db.ProjectLandOwners
                .Include(lo => lo.Project)
                .Include(lo => lo.PaymentStatus)
                .Where(lo => !projectId.HasValue || lo.ProjectId == projectId.Value)
                .OrderByDescending(lo => lo.CreatedAt)
                .ToListAsync();

            var csv = new System.Text.StringBuilder();

            // Header
            csv.AppendLine("Payment Type,Name,Project,Amount,Status,Payment Date,Created Date");

            // Allowance payments
            foreach (var payment in allowancePayments)
            {
                csv.AppendLine($"\"Allowance\",\"{payment.Person?.FullName ?? "N/A"}\",\"{payment.Project?.Name ?? "N/A"}\",{payment.Amount},\"{payment.PaymentStatus?.Name ?? "N/A"}\",\"{payment.PaymentDate?.ToString("yyyy-MM-dd") ?? "N/A"}\",\"{payment.CreatedAt:yyyy-MM-dd}\"");
            }

            // Land payments
            foreach (var land in landPayments)
            {
                csv.AppendLine($"\"Land Compensation\",\"{land.FullName}\",\"{land.Project?.Name ?? "N/A"}\",{land.PaidAmount},\"{land.PaymentStatus?.Name ?? "N/A"}\",\"{land.CreatedAt:yyyy-MM-dd}\",\"{land.CreatedAt:yyyy-MM-dd}\"");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = projectId.HasValue ? $"Payments_Project_{projectId}_{DateTime.Now:yyyyMMdd}.csv" : $"All_Payments_{DateTime.Now:yyyyMMdd}.csv";

            return File(bytes, "text/csv", fileName);
        }

        // Create new allowance payment - ADMIN ONLY
        [HttpGet]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateAllowancePayment()
        {
            return RedirectToAction("Create", "AllowancePayments");
        }

        // Create new land payment - ADMIN ONLY
        [HttpGet]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateLandPayment()
        {
            return RedirectToAction("Create", "ProjectLandOwners");
        }

        // Delete allowance payment - ADMIN ONLY
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> DeleteAllowancePayment(int id)
        {
            try
            {
                var payment = await _db.AllowancePayments.FindAsync(id);
                if (payment != null)
                {
                    payment.IsDeleted = true;
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AllowancePayment", id.ToString(), "DELETE",
                        new { PaymentId = id }, User.Identity?.Name);

                    TempData["Success"] = "Allowance payment deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Allowance payment not found!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting allowance payment: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // Delete land payment - ADMIN ONLY
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> DeleteLandPayment(int id)
        {
            try
            {
                var landOwner = await _db.ProjectLandOwners.FindAsync(id);
                if (landOwner != null)
                {
                    _db.ProjectLandOwners.Remove(landOwner);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("ProjectLandOwner", id.ToString(), "DELETE",
                        new { LandOwnerId = id }, User.Identity?.Name);

                    TempData["Success"] = "Land payment record deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Land payment record not found!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting land payment: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }
    }

    public class CombinedPaymentsViewModel
    {
        public List<AllowancePayment> AllowancePayments { get; set; } = new();
        public List<ProjectLandOwner> LandPayments { get; set; } = new();

        // Counts
        public int TotalAllowancePayments { get; set; }
        public int PaidAllowancePayments { get; set; }
        public int TotalLandPayments { get; set; }
        public int PaidLandPayments { get; set; }
        public int TotalPayments { get; set; }

        // Amounts
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAllowanceAmount { get; set; }
        public decimal PendingAllowanceAmount { get; set; }
        public decimal ApprovedAllowanceAmount { get; set; }

        public decimal TotalLandAmount { get; set; }
        public decimal PaidLandAmount { get; set; }
        public decimal PendingLandAmount { get; set; }

        // Totals
        public decimal TotalAmount { get; set; }
        public decimal TotalPaidAmount { get; set; }
        public decimal TotalPendingAmount { get; set; }

        // Percentages
        public decimal AllowanceCompletionPercentage { get; set; }
        public decimal LandCompletionPercentage { get; set; }
    }
}