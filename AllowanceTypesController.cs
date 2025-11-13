using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class AllowanceTypesController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly IAuditService _audit;
        private readonly ILogger<AllowanceTypesController> _logger;

        public AllowanceTypesController(ResettlementDbContext db, IAuditService audit, ILogger<AllowanceTypesController> logger)
        {
            _db = db;
            _audit = audit;
            _logger = logger;
        }

        public async Task<IActionResult> Index(int projectId)
        {
            var allowanceTypes = await _db.AllowanceTypes
                .Include(at => at.Project)
                .Where(at => at.ProjectId == projectId)
                .OrderBy(at => at.Name)
                .ToListAsync();

            ViewBag.ProjectId = projectId;
            var project = await _db.Projects.FindAsync(projectId);
            ViewBag.ProjectName = project?.Name;

            return View(allowanceTypes);
        }

        public async Task<IActionResult> Create(int projectId)
        {
            ViewBag.ProjectId = projectId;
            var project = await _db.Projects.FindAsync(projectId);
            ViewBag.ProjectName = project?.Name;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AllowanceType allowanceType)
        {
            if (ModelState.IsValid)
            {
                // Check if allowance type with same name already exists in this project
                if (await _db.AllowanceTypes.AnyAsync(at =>
                    at.ProjectId == allowanceType.ProjectId &&
                    at.Name == allowanceType.Name))
                {
                    ModelState.AddModelError("Name", "An allowance type with this name already exists in this project.");

                    ViewBag.ProjectId = allowanceType.ProjectId;
                    var project = await _db.Projects.FindAsync(allowanceType.ProjectId);
                    ViewBag.ProjectName = project?.Name;
                    return View(allowanceType);
                }

                allowanceType.CreatedBy = User.Identity?.Name;
                allowanceType.CreatedAt = DateTime.UtcNow;

                _db.AllowanceTypes.Add(allowanceType);
                await _db.SaveChangesAsync();

                await _audit.LogAsync("AllowanceType", allowanceType.AllowanceTypeId.ToString(), "CREATE",
                    new { allowanceType.Name, allowanceType.DefaultAmount, allowanceType.ProjectId },
                    User.Identity?.Name);

                TempData["Success"] = "Allowance type created successfully!";
                return RedirectToAction(nameof(Index), new { projectId = allowanceType.ProjectId });
            }

            ViewBag.ProjectId = allowanceType.ProjectId;
            var projectReload = await _db.Projects.FindAsync(allowanceType.ProjectId);
            ViewBag.ProjectName = projectReload?.Name;
            return View(allowanceType);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var allowanceType = await _db.AllowanceTypes
                .Include(at => at.Project)
                .FirstOrDefaultAsync(at => at.AllowanceTypeId == id);

            if (allowanceType == null)
            {
                return NotFound();
            }

            return View(allowanceType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AllowanceType allowanceType)
        {
            if (id != allowanceType.AllowanceTypeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingType = await _db.AllowanceTypes.FindAsync(id);
                    if (existingType == null)
                    {
                        return NotFound();
                    }

                    // Check if another allowance type with same name exists in this project
                    if (await _db.AllowanceTypes.AnyAsync(at =>
                        at.ProjectId == allowanceType.ProjectId &&
                        at.Name == allowanceType.Name &&
                        at.AllowanceTypeId != id))
                    {
                        ModelState.AddModelError("Name", "An allowance type with this name already exists in this project.");
                        return View(allowanceType);
                    }

                    existingType.Name = allowanceType.Name;
                    existingType.Description = allowanceType.Description;
                    existingType.DefaultAmount = allowanceType.DefaultAmount;

                    _db.AllowanceTypes.Update(existingType);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AllowanceType", allowanceType.AllowanceTypeId.ToString(), "UPDATE",
                        new { allowanceType.Name, allowanceType.DefaultAmount }, User.Identity?.Name);

                    TempData["Success"] = "Allowance type updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await AllowanceTypeExists(allowanceType.AllowanceTypeId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index), new { projectId = allowanceType.ProjectId });
            }
            return View(allowanceType);
        }

        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int id)
        {
            var allowanceType = await _db.AllowanceTypes
                .Include(at => at.Project)
                .Include(at => at.AllowancePayments)
                .FirstOrDefaultAsync(at => at.AllowanceTypeId == id);

            if (allowanceType == null)
            {
                return NotFound();
            }

            // Get ALL voucher count (including soft-deleted ones)
            var allVoucherCount = await _db.Vouchers
                .CountAsync(v => v.AllowanceTypeId == id); // No Status filter

            ViewBag.AllVoucherCount = allVoucherCount;

            return View(allowanceType);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var allowanceType = await _db.AllowanceTypes
                    .Include(at => at.AllowancePayments)
                    .FirstOrDefaultAsync(at => at.AllowanceTypeId == id);

                if (allowanceType == null)
                {
                    TempData["Error"] = "Allowance type not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check for related data with detailed counts

                // Check for allowance payments (only non-deleted ones)
                var paymentCount = await _db.AllowancePayments
                    .CountAsync(ap => ap.AllowanceTypeId == id && !ap.IsDeleted);

                // ✅ CRITICAL FIX: Check for ALL vouchers (including soft-deleted ones)
                var allVoucherCount = await _db.Vouchers
                    .CountAsync(v => v.AllowanceTypeId == id); // Remove the Status filter

                // If there are related records, show detailed error
                if (paymentCount > 0 || allVoucherCount > 0)
                {
                    var errorDetails = new List<string>();
                    if (paymentCount > 0) errorDetails.Add($"{paymentCount} allowance payments");
                    if (allVoucherCount > 0) errorDetails.Add($"{allVoucherCount} vouchers (including deleted ones)");

                    TempData["Error"] = $"Cannot delete allowance type '{allowanceType.Name}' because it has related {string.Join(" and ", errorDetails)}. " +
                                       "Please delete all related data first.";

                    return RedirectToAction(nameof(Delete), new { id });
                }

                // Use transaction for safety
                using var transaction = await _db.Database.BeginTransactionAsync();

                try
                {
                    // Safety measure: Set AllowanceTypeId to NULL for any remaining vouchers
                    var remainingVouchers = await _db.Vouchers
                        .Where(v => v.AllowanceTypeId == id)
                        .ToListAsync();

                    foreach (var voucher in remainingVouchers)
                    {
                        voucher.AllowanceTypeId = null;
                        _db.Vouchers.Update(voucher);
                    }

                    if (remainingVouchers.Any())
                    {
                        await _db.SaveChangesAsync();
                    }

                    // Now delete the allowance type
                    _db.AllowanceTypes.Remove(allowanceType);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    await _audit.LogAsync("AllowanceType", allowanceType.AllowanceTypeId.ToString(), "DELETE",
                        new { allowanceType.Name }, User.Identity?.Name);

                    TempData["Success"] = "Allowance type deleted successfully!";
                    return RedirectToAction(nameof(Index), new { projectId = allowanceType.ProjectId });
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error deleting allowance type {AllowanceTypeId}", id);
                TempData["Error"] = $"Database constraint error: {ex.InnerException?.Message ?? ex.Message}. " +
                                   "There might be hidden database constraints. Please use the debug tool to identify the issue.";
                return RedirectToAction(nameof(Delete), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error deleting allowance type {AllowanceTypeId}", id);
                TempData["Error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // POST: AllowanceTypes/ForceDeleteVouchers/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> ForceDeleteVouchers(int id)
        {
            try
            {
                var allowanceType = await _db.AllowanceTypes.FindAsync(id);
                if (allowanceType == null)
                {
                    TempData["Error"] = "Allowance type not found.";
                    return RedirectToAction(nameof(Index), new { projectId = allowanceType?.ProjectId });
                }

                // Get ALL vouchers linked to this allowance type (including soft-deleted ones)
                var vouchers = await _db.Vouchers
                    .Where(v => v.AllowanceTypeId == id)
                    .Include(v => v.AllowancePayments)
                    .ToListAsync();

                using var transaction = await _db.Database.BeginTransactionAsync();

                try
                {
                    int processedVouchers = 0;

                    foreach (var voucher in vouchers)
                    {
                        // Remove the foreign key constraint by setting AllowanceTypeId to null
                        voucher.AllowanceTypeId = null;
                        _db.Vouchers.Update(voucher);
                        processedVouchers++;
                    }

                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = $"Successfully processed {processedVouchers} vouchers linked to allowance type '{allowanceType.Name}' by removing their allowance type reference.";
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                return RedirectToAction(nameof(Delete), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error processing vouchers: {ex.Message}";
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        private async Task<bool> AllowanceTypeExists(int id)
        {
            return await _db.AllowanceTypes.AnyAsync(e => e.AllowanceTypeId == id);
        }
    }
}