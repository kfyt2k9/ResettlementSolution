using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class CommunitiesController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly IAuditService _audit;

        public CommunitiesController(ResettlementDbContext db, IAuditService audit)
        {
            _db = db;
            _audit = audit;
        }

        public async Task<IActionResult> Index(int projectId)
        {
            var communities = await _db.Communities
                .Include(c => c.Project)
                .Include(c => c.AffectedPeople)
                .Where(c => c.ProjectId == projectId)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.ProjectId = projectId;
            var project = await _db.Projects.FindAsync(projectId);
            ViewBag.ProjectName = project?.Name;

            return View(communities);
        }

        public IActionResult Create(int projectId)
        {
            ViewBag.ProjectId = projectId;
            var project = _db.Projects.Find(projectId);
            ViewBag.ProjectName = project?.Name;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Community community)
        {
            if (ModelState.IsValid)
            {
                community.CreatedBy = User.Identity?.Name;
                community.CreatedAt = DateTime.UtcNow;

                _db.Communities.Add(community);
                await _db.SaveChangesAsync();

                await _audit.LogAsync("Community", community.CommunityId.ToString(), "CREATE",
                    new { community.Name, community.ProjectId }, User.Identity?.Name);

                TempData["Success"] = "Community created successfully!";
                return RedirectToAction(nameof(Index), new { projectId = community.ProjectId });
            }

            ViewBag.ProjectId = community.ProjectId;
            var project = await _db.Projects.FindAsync(community.ProjectId);
            ViewBag.ProjectName = project?.Name;
            return View(community);
        }
        // ADD THESE METHODS TO CommunitiesController.cs
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int id)
        {
            var community = await _db.Communities
                .Include(c => c.Project)
                .Include(c => c.AffectedPeople)
                .FirstOrDefaultAsync(c => c.CommunityId == id);

            if (community == null)
            {
                return NotFound();
            }

            return View(community);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var community = await _db.Communities
                .Include(c => c.AffectedPeople)
                .FirstOrDefaultAsync(c => c.CommunityId == id);

            if (community != null)
            {
                // Check if community has affected people
                if (community.AffectedPeople?.Any() == true)
                {
                    TempData["Error"] = "Cannot delete community because it has associated affected people. Please delete or move the people first.";
                    return RedirectToAction(nameof(Index), new { projectId = community.ProjectId });
                }

                _db.Communities.Remove(community);
                await _db.SaveChangesAsync();

                await _audit.LogAsync("Community", community.CommunityId.ToString(), "DELETE",
                    new { community.Name, community.ProjectId }, User.Identity?.Name);

                TempData["Success"] = "Community deleted successfully!";
            }

            return RedirectToAction(nameof(Index), new { projectId = community?.ProjectId });
        }
    }
}