using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class ProjectsController : Controller
    {
        private readonly ResettlementDbContext _context;

        public ProjectsController(ResettlementDbContext context)
        {
            _context = context;
        }

        // GET: Projects
        public async Task<IActionResult> Index(string? q)
        {
            var query = _context.Projects
                .Include(p => p.Communities!)
                    .ThenInclude(c => c.AffectedPeople)
                .Include(p => p.LandOwners)
                .Include(p => p.Vouchers!.Where(v => v.Status != "Deleted")) // Include non-deleted vouchers
                .AsSplitQuery()
                .AsQueryable();

            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(p =>
                    p.Name.Contains(q) ||
                    p.Code.Contains(q) ||
                    p.Location.Contains(q) ||
                    (p.Description != null && p.Description.Contains(q)));
            }

            var projects = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(projects);
        }

        // GET: Projects/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var project = await _context.Projects
                .Include(p => p.Communities!)
                    .ThenInclude(c => c.AffectedPeople)
                .Include(p => p.AllowanceTypes)
                .Include(p => p.LandOwners!)
                    .ThenInclude(lo => lo.PaymentStatus)
                .Include(p => p.Vouchers!.Where(v => v.Status != "Deleted")) // Include non-deleted vouchers
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }

        // GET: Projects/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Projects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Project project)
        {
            if (ModelState.IsValid)
            {
                project.CreatedBy = User.Identity?.Name;
                project.CreatedAt = DateTime.UtcNow;

                _context.Add(project);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Project created successfully!";
                return RedirectToAction(nameof(Index));
            }

            return View(project);
        }

        // GET: Projects/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }
            return View(project);
        }

        // POST: Projects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Project project)
        {
            if (id != project.ProjectId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingProject = await _context.Projects.FindAsync(id);
                    if (existingProject == null)
                    {
                        return NotFound();
                    }

                    // Update only the editable properties
                    existingProject.Name = project.Name;
                    existingProject.Code = project.Code;
                    existingProject.Location = project.Location;
                    existingProject.Description = project.Description;

                    _context.Update(existingProject);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Project updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjectExists(project.ProjectId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(project);
        }

        // GET: Projects/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var project = await _context.Projects
                .Include(p => p.Communities!)
                    .ThenInclude(c => c.AffectedPeople)
                .Include(p => p.AllowanceTypes)
                .Include(p => p.LandOwners)
                .Include(p => p.Vouchers!.Where(v => v.Status != "Deleted")) // Only include non-deleted vouchers
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
            {
                TempData["Error"] = "Project not found.";
                return RedirectToAction(nameof(Index));
            }

            // Calculate counts for the view - only count non-deleted vouchers
            ViewBag.TotalCommunities = project.Communities?.Count ?? 0;
            ViewBag.TotalAffectedPeople = project.Communities?
                .Sum(c => c.AffectedPeople?.Count ?? 0) ?? 0;
            ViewBag.TotalAllowanceTypes = project.AllowanceTypes?.Count ?? 0;
            ViewBag.TotalLandOwners = project.LandOwners?.Count ?? 0;
            ViewBag.TotalVouchers = project.Vouchers?.Count(v => v.Status != "Deleted") ?? 0; // Only count non-deleted

            return View(project);
        }

        // POST: Projects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var project = await _context.Projects
                    .Include(p => p.Communities!)
                        .ThenInclude(c => c.AffectedPeople!)
                            .ThenInclude(ap => ap.AllowancePayments)
                    .Include(p => p.AllowanceTypes)
                    .Include(p => p.LandOwners)
                    .Include(p => p.Vouchers!)
                        .ThenInclude(v => v.AllowancePayments)
                    .FirstOrDefaultAsync(p => p.ProjectId == id);

                if (project == null)
                {
                    TempData["Error"] = "Project not found.";
                    return RedirectToAction(nameof(Index));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Delete all related data including soft-deleted vouchers

                    // 1. Delete allowance payments
                    var allowancePayments = project.Communities?
                        .SelectMany(c => c.AffectedPeople ?? new List<AffectedPerson>())
                        .SelectMany(ap => ap.AllowancePayments ?? new List<AllowancePayment>())
                        .ToList() ?? new List<AllowancePayment>();

                    if (allowancePayments.Any())
                    {
                        _context.AllowancePayments.RemoveRange(allowancePayments);
                    }

                    // 2. Delete vouchers and their payments (including soft-deleted ones)
                    if (project.Vouchers?.Any() == true)
                    {
                        foreach (var voucher in project.Vouchers)
                        {
                            if (voucher.AllowancePayments?.Any() == true)
                            {
                                _context.AllowancePayments.RemoveRange(voucher.AllowancePayments);
                            }
                            _context.Vouchers.Remove(voucher);
                        }
                    }

                    // 3. Delete other related entities
                    if (project.Communities?.Any() == true)
                    {
                        foreach (var community in project.Communities)
                        {
                            if (community.AffectedPeople?.Any() == true)
                            {
                                _context.AffectedPeople.RemoveRange(community.AffectedPeople);
                            }
                        }
                        _context.Communities.RemoveRange(project.Communities);
                    }

                    if (project.AllowanceTypes?.Any() == true)
                    {
                        _context.AllowanceTypes.RemoveRange(project.AllowanceTypes);
                    }

                    if (project.LandOwners?.Any() == true)
                    {
                        _context.ProjectLandOwners.RemoveRange(project.LandOwners);
                    }

                    // 4. Finally delete the project
                    _context.Projects.Remove(project);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = $"Project '{project.Name}' deleted successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = "Database error: " + ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // GET: Projects/DeleteLandOwner/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteLandOwner(int id)
        {
            var landOwner = await _context.ProjectLandOwners
                .Include(lo => lo.Project)
                .FirstOrDefaultAsync(lo => lo.LandOwnerId == id);

            if (landOwner == null)
            {
                return NotFound();
            }

            return View(landOwner);
        }

        // POST: Projects/DeleteLandOwner/5
        [HttpPost, ActionName("DeleteLandOwner")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteLandOwnerConfirmed(int id)
        {
            var landOwner = await _context.ProjectLandOwners.FindAsync(id);
            if (landOwner != null)
            {
                var projectId = landOwner.ProjectId; // Store project ID before deletion

                _context.ProjectLandOwners.Remove(landOwner);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Land owner deleted successfully!";
                return RedirectToAction(nameof(Details), new { id = projectId });
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Debug action to check land owners
        public async Task<IActionResult> DebugLandOwners(int projectId)
        {
            var project = await _context.Projects
                .Include(p => p.LandOwners)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null)
            {
                return NotFound();
            }

            ViewBag.ProjectName = project.Name;
            ViewBag.LandOwnersCount = project.LandOwners?.Count ?? 0;
            ViewBag.LandOwners = project.LandOwners?.ToList();

            // Also get raw count from database
            var rawCount = await _context.ProjectLandOwners
                .Where(lo => lo.ProjectId == projectId)
                .CountAsync();

            ViewBag.RawCount = rawCount;

            return View();
        }

        private bool ProjectExists(int id)
        {
            return _context.Projects.Any(e => e.ProjectId == id);
        }
    }
}