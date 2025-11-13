using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Models;
using ResettlementSolution.Data;
using Microsoft.AspNetCore.Authorization;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class ProjectLandOwnersController : Controller
    {
        private readonly ResettlementDbContext _context;

        public ProjectLandOwnersController(ResettlementDbContext context)
        {
            _context = context;
        }

        // GET: ProjectLandOwners
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Index()
        {
            var landOwners = await _context.ProjectLandOwners
                .Include(p => p.Project)
                .Include(p => p.PaymentStatus)
                .ToListAsync();

            // Check if user is admin for view logic
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(landOwners);
        }

        // GET: ProjectLandOwners/Details/5
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var projectLandOwner = await _context.ProjectLandOwners
                .Include(p => p.Project)
                .Include(p => p.PaymentStatus)
                .FirstOrDefaultAsync(m => m.LandOwnerId == id);

            if (projectLandOwner == null)
            {
                return NotFound();
            }

            // Check if user is admin for view logic
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(projectLandOwner);
        }

        // GET: ProjectLandOwners/Create
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create()
        {
            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "Name");
            ViewData["PaymentStatusId"] = new SelectList(_context.PaymentStatuses, "PaymentStatusId", "Name");
            await LoadCustomFieldsViewData();
            return View();
        }

        // POST: ProjectLandOwners/Create
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectLandOwner projectLandOwner, Dictionary<int, string> customFieldValues)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Calculate remaining amount
                    projectLandOwner.RemainingAmount = projectLandOwner.LandValue - projectLandOwner.PaidAmount;

                    // Set created info
                    projectLandOwner.CreatedBy = User.Identity?.Name ?? "System";
                    projectLandOwner.CreatedAt = DateTime.UtcNow;

                    _context.Add(projectLandOwner);
                    await _context.SaveChangesAsync();

                    // Save custom field values
                    if (customFieldValues != null)
                    {
                        foreach (var (fieldId, value) in customFieldValues)
                        {
                            if (!string.IsNullOrEmpty(value))
                            {
                                var customValue = new LandOwnerCustomValue
                                {
                                    LandOwnerId = projectLandOwner.LandOwnerId,
                                    CustomFieldId = fieldId,
                                    FieldValue = value,
                                    CreatedAt = DateTime.UtcNow
                                };
                                _context.LandOwnerCustomValues.Add(customValue);
                            }
                        }
                        await _context.SaveChangesAsync();
                    }

                    await transaction.CommitAsync();

                    TempData["Success"] = "Land owner created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("", $"Error creating land owner: {ex.Message}");
                }
            }

            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "Name", projectLandOwner.ProjectId);
            ViewData["PaymentStatusId"] = new SelectList(_context.PaymentStatuses, "PaymentStatusId", "Name", projectLandOwner.PaymentStatusId);
            await LoadCustomFieldsViewData();
            return View(projectLandOwner);
        }

        // GET: ProjectLandOwners/Edit/5
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var projectLandOwner = await _context.ProjectLandOwners
                .Include(p => p.Project)
                .Include(p => p.PaymentStatus)
                .FirstOrDefaultAsync(m => m.LandOwnerId == id);

            if (projectLandOwner == null)
            {
                return NotFound();
            }

            // Load custom field values safely
            var customValues = await _context.LandOwnerCustomValues
                .Where(cv => cv.LandOwnerId == id)
                .Include(cv => cv.CustomField)
                .ToListAsync();

            ViewBag.CustomFieldValues = customValues?
                .ToDictionary(cv => cv.CustomFieldId, cv => cv.FieldValue ?? string.Empty)
                ?? new Dictionary<int, string>();

            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "Name", projectLandOwner.ProjectId);
            ViewData["PaymentStatusId"] = new SelectList(_context.PaymentStatuses, "PaymentStatusId", "Name", projectLandOwner.PaymentStatusId);
            await LoadCustomFieldsViewData();
            return View(projectLandOwner);
        }

        // POST: ProjectLandOwners/Edit/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectLandOwner projectLandOwner, Dictionary<int, string?>? customFieldValues)
        {
            if (id != projectLandOwner.LandOwnerId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Recalculate remaining amount
                    projectLandOwner.RemainingAmount = projectLandOwner.LandValue - projectLandOwner.PaidAmount;

                    _context.Update(projectLandOwner);

                    // Update custom field values
                    if (customFieldValues != null)
                    {
                        foreach (var (fieldId, value) in customFieldValues)
                        {
                            var existingValue = await _context.LandOwnerCustomValues
                                .FirstOrDefaultAsync(cv => cv.LandOwnerId == id && cv.CustomFieldId == fieldId);

                            if (existingValue != null)
                            {
                                if (string.IsNullOrEmpty(value))
                                {
                                    _context.LandOwnerCustomValues.Remove(existingValue);
                                }
                                else
                                {
                                    existingValue.FieldValue = value;
                                    existingValue.UpdatedAt = DateTime.UtcNow;
                                    _context.LandOwnerCustomValues.Update(existingValue);
                                }
                            }
                            else if (!string.IsNullOrEmpty(value))
                            {
                                var newValue = new LandOwnerCustomValue
                                {
                                    LandOwnerId = id,
                                    CustomFieldId = fieldId,
                                    FieldValue = value,
                                    CreatedAt = DateTime.UtcNow
                                };
                                _context.LandOwnerCustomValues.Add(newValue);
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = "Land owner updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    await transaction.RollbackAsync();
                    if (!ProjectLandOwnerExists(projectLandOwner.LandOwnerId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("", $"Error updating land owner: {ex.Message}");
                }
            }

            ViewData["ProjectId"] = new SelectList(_context.Projects, "ProjectId", "Name", projectLandOwner.ProjectId);
            ViewData["PaymentStatusId"] = new SelectList(_context.PaymentStatuses, "PaymentStatusId", "Name", projectLandOwner.PaymentStatusId);
            await LoadCustomFieldsViewData();
            return View(projectLandOwner);
        }

        // GET: ProjectLandOwners/Delete/5
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var projectLandOwner = await _context.ProjectLandOwners
                .Include(p => p.Project)
                .Include(p => p.PaymentStatus)
                .FirstOrDefaultAsync(m => m.LandOwnerId == id);

            if (projectLandOwner == null)
            {
                return NotFound();
            }

            return View(projectLandOwner);
        }

        // POST: ProjectLandOwners/Delete/5
        [HttpPost, ActionName("Delete")]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var projectLandOwner = await _context.ProjectLandOwners.FindAsync(id);
            if (projectLandOwner != null)
            {
                // Delete associated custom field values first
                var customValues = _context.LandOwnerCustomValues.Where(cv => cv.LandOwnerId == id);
                _context.LandOwnerCustomValues.RemoveRange(customValues);

                _context.ProjectLandOwners.Remove(projectLandOwner);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Land owner deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Land owner not found!";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ProjectLandOwnerExists(int id)
        {
            return _context.ProjectLandOwners.Any(e => e.LandOwnerId == id);
        }

        private async Task LoadCustomFieldsViewData()
        {
            try
            {
                // FIXED: Use CustomFields instead of LandOwnerCustomFields
                var customFields = await _context.CustomFields
                    .Where(cf => cf.IsActive)
                    .OrderBy(cf => cf.DisplayOrder)
                    .ThenBy(cf => cf.FieldName)
                    .ToListAsync();

                ViewBag.CustomFields = customFields;
            }
            catch (Exception ex)
            {
                // Log error and return empty list
                System.Diagnostics.Debug.WriteLine($"Error loading custom fields: {ex.Message}");
                ViewBag.CustomFields = new List<CustomField>();
            }
        }
    }
}