using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class AffectedPeopleController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly IAuditService _audit;
        private readonly IFileUploadService _fileUploadService;

        public AffectedPeopleController(ResettlementDbContext db, IAuditService audit, IFileUploadService fileUploadService)
        {
            _db = db;
            _audit = audit;
            _fileUploadService = fileUploadService;
        }

        // GET: AffectedPeople
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Index(int projectId, int? communityId = null)
        {
            var query = _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.PaymentStatus)
                .Where(p => p.ProjectId == projectId);

            // Filter by community if communityId is provided
            if (communityId.HasValue)
            {
                query = query.Where(p => p.CommunityId == communityId.Value);
                ViewBag.CommunityId = communityId.Value;

                var community = await _db.Communities.FindAsync(communityId.Value);
                ViewBag.CommunityName = community?.Name ?? "Unknown Community";
            }

            var people = await query.OrderBy(p => p.FullName).ToListAsync();

            ViewBag.ProjectId = projectId;
            var project = await _db.Projects.FindAsync(projectId);
            ViewBag.ProjectName = project?.Name ?? "Unknown Project";

            // Get all communities for this project for the filter dropdown
            var communities = await _db.Communities
                .Where(c => c.ProjectId == projectId)
                .OrderBy(c => c.Name)
                .ToListAsync();
            ViewBag.Communities = communities;

            // Check if user is admin for view logic
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(people);
        }

        // GET: AffectedPeople/Details/5
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Details(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.PaymentStatus)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person == null)
            {
                TempData["Error"] = "Affected person not found.";
                return RedirectToAction(nameof(Index), new { projectId = 0 });
            }

            // Check if user is admin for view logic
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(person);
        }

        // GET: AffectedPeople/ManageAllowances/5
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> ManageAllowances(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.PaymentStatus)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person == null)
            {
                TempData["Error"] = "Affected person not found.";
                return RedirectToAction(nameof(Index), new { projectId = 0 });
            }

            var allowanceTypes = await _db.AllowanceTypes
                .Where(at => at.ProjectId == person.ProjectId)
                .ToListAsync();

            var paymentStatuses = await _db.PaymentStatuses.ToListAsync();

            ViewBag.AllowanceTypes = allowanceTypes;
            ViewBag.PaymentStatuses = paymentStatuses;

            return View(person);
        }

        // GET: AffectedPeople/Create
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create(int projectId)
        {
            var communities = await _db.Communities
                .Where(c => c.ProjectId == projectId)
                .ToListAsync();

            ViewBag.Communities = communities;
            ViewBag.ProjectId = projectId;

            var project = await _db.Projects.FindAsync(projectId);
            ViewBag.ProjectName = project?.Name ?? "Unknown Project";

            // Create a new person with the project ID pre-set
            var person = new AffectedPerson
            {
                ProjectId = projectId
            };

            return View(person);
        }

        // POST: AffectedPeople/Create
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AffectedPerson person)
        {
            // Validate custom business rules
            var validationResults = person.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(person));
            foreach (var validationResult in validationResults)
            {
                ModelState.AddModelError("", validationResult.ErrorMessage ?? "Validation error occurred.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Handle profile image upload
                    if (person.ProfileImageFile != null && person.ProfileImageFile.Length > 0)
                    {
                        try
                        {
                            person.ProfileImagePath = await _fileUploadService.UploadProfileImageAsync(person.ProfileImageFile);
                        }
                        catch (Exception ex)
                        {
                            ModelState.AddModelError("ProfileImageFile", ex.Message);
                            return View(person);
                        }
                    }

                    // Set audit fields
                    person.CreatedBy = User.Identity?.Name ?? "System";
                    person.CreatedAt = DateTime.UtcNow;

                    // Validate that if deceased, date of death is provided
                    if (person.IsDeceased && !person.DateOfDeath.HasValue)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death is required when marking as deceased.");
                        return View(person);
                    }

                    // Validate date logic
                    if (person.DateOfBirth.HasValue && person.DateOfBirth.Value > DateTime.Today)
                    {
                        ModelState.AddModelError("DateOfBirth", "Date of Birth cannot be in the future.");
                        return View(person);
                    }

                    if (person.DateOfDeath.HasValue && person.DateOfDeath.Value > DateTime.Today)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death cannot be in the future.");
                        return View(person);
                    }

                    if (person.DateOfBirth.HasValue && person.DateOfDeath.HasValue && person.DateOfDeath.Value <= person.DateOfBirth.Value)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death must be after Date of Birth.");
                        return View(person);
                    }

                    _db.AffectedPeople.Add(person);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AffectedPerson", person.PersonId.ToString(), "CREATE",
                        new
                        {
                            person.FullName,
                            person.FatherName,
                            person.GovernmentId,
                            person.Gender,
                            person.CommunityId,
                            person.ProjectId,
                            HasProfileImage = !string.IsNullOrEmpty(person.ProfileImagePath),
                            person.IsDeceased
                        },
                        User.Identity?.Name ?? "System");

                    TempData["Success"] = $"Affected person '{person.FullName}' added successfully!";
                    return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError("", "An error occurred while saving. Please try again.");
                    // Log the exception
                    System.Diagnostics.Debug.WriteLine($"Database update error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An unexpected error occurred. Please try again.");
                    // Log the exception
                    System.Diagnostics.Debug.WriteLine($"Unexpected error: {ex.Message}");
                }
            }

            // If we got this far, something failed; redisplay form
            var communities = await _db.Communities
                .Where(c => c.ProjectId == person.ProjectId)
                .ToListAsync();

            ViewBag.Communities = communities;
            ViewBag.ProjectId = person.ProjectId;
            var project = await _db.Projects.FindAsync(person.ProjectId);
            ViewBag.ProjectName = project?.Name ?? "Unknown Project";

            return View(person);
        }

        // GET: AffectedPeople/Edit/5
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person == null)
            {
                TempData["Error"] = "Affected person not found.";
                return RedirectToAction(nameof(Index), new { projectId = 0 });
            }

            var communities = await _db.Communities
                .Where(c => c.ProjectId == person.ProjectId)
                .ToListAsync();

            ViewBag.Communities = communities;
            return View(person);
        }

        // POST: AffectedPeople/Edit/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AffectedPerson person)
        {
            if (id != person.PersonId)
            {
                TempData["Error"] = "Invalid person ID.";
                return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
            }

            // Validate custom business rules
            var validationResults = person.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(person));
            foreach (var validationResult in validationResults)
            {
                ModelState.AddModelError("", validationResult.ErrorMessage ?? "Validation error occurred.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingPerson = await _db.AffectedPeople.FindAsync(id);
                    if (existingPerson == null)
                    {
                        TempData["Error"] = "Affected person not found.";
                        return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
                    }

                    // Handle profile image upload
                    if (person.ProfileImageFile != null && person.ProfileImageFile.Length > 0)
                    {
                        try
                        {
                            // Delete old image if exists
                            if (!string.IsNullOrEmpty(existingPerson.ProfileImagePath))
                            {
                                await _fileUploadService.DeleteProfileImageAsync(existingPerson.ProfileImagePath);
                            }

                            // Upload new image
                            existingPerson.ProfileImagePath = await _fileUploadService.UploadProfileImageAsync(person.ProfileImageFile);
                        }
                        catch (Exception ex)
                        {
                            ModelState.AddModelError("ProfileImageFile", ex.Message);

                            var communities = await _db.Communities
                                .Where(c => c.ProjectId == person.ProjectId)
                                .ToListAsync();

                            ViewBag.Communities = communities;
                            return View(person);
                        }
                    }

                    // Validate business rules
                    if (person.IsDeceased && !person.DateOfDeath.HasValue)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death is required when marking as deceased.");
                        var communities = await _db.Communities
                            .Where(c => c.ProjectId == person.ProjectId)
                            .ToListAsync();
                        ViewBag.Communities = communities;
                        return View(person);
                    }

                    if (person.DateOfBirth.HasValue && person.DateOfBirth.Value > DateTime.Today)
                    {
                        ModelState.AddModelError("DateOfBirth", "Date of Birth cannot be in the future.");
                        var communities = await _db.Communities
                            .Where(c => c.ProjectId == person.ProjectId)
                            .ToListAsync();
                        ViewBag.Communities = communities;
                        return View(person);
                    }

                    if (person.DateOfDeath.HasValue && person.DateOfDeath.Value > DateTime.Today)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death cannot be in the future.");
                        var communities = await _db.Communities
                            .Where(c => c.ProjectId == person.ProjectId)
                            .ToListAsync();
                        ViewBag.Communities = communities;
                        return View(person);
                    }

                    if (person.DateOfBirth.HasValue && person.DateOfDeath.HasValue && person.DateOfDeath.Value <= person.DateOfBirth.Value)
                    {
                        ModelState.AddModelError("DateOfDeath", "Date of Death must be after Date of Birth.");
                        var communities = await _db.Communities
                            .Where(c => c.ProjectId == person.ProjectId)
                            .ToListAsync();
                        ViewBag.Communities = communities;
                        return View(person);
                    }

                    // Update properties
                    existingPerson.FullName = person.FullName;
                    existingPerson.FatherName = person.FatherName ?? existingPerson.FatherName;
                    existingPerson.GovernmentId = person.GovernmentId ?? existingPerson.GovernmentId;
                    existingPerson.ContactPhone = person.ContactPhone ?? existingPerson.ContactPhone;
                    existingPerson.Address = person.Address ?? existingPerson.Address;
                    existingPerson.LandArea = person.LandArea ?? existingPerson.LandArea;
                    existingPerson.LandLocation = person.LandLocation ?? existingPerson.LandLocation;
                    existingPerson.PropertyType = person.PropertyType ?? existingPerson.PropertyType;
                    existingPerson.CommunityId = person.CommunityId;
                    existingPerson.DateOfBirth = person.DateOfBirth ?? existingPerson.DateOfBirth;
                    existingPerson.Gender = person.Gender ?? existingPerson.Gender;
                    existingPerson.IsDeceased = person.IsDeceased;
                    existingPerson.DateOfDeath = person.DateOfDeath ?? existingPerson.DateOfDeath;
                    existingPerson.KhasraNo = person.KhasraNo;
                    existingPerson.RegisterNo = person.RegisterNo ?? existingPerson.RegisterNo;
                    existingPerson.ItemNo = person.ItemNo ?? existingPerson.ItemNo;
                    existingPerson.DamagesDetails = person.DamagesDetails ?? existingPerson.DamagesDetails;
                    existingPerson.Remarks = person.Remarks ?? existingPerson.Remarks;

                    _db.AffectedPeople.Update(existingPerson);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AffectedPerson", person.PersonId.ToString(), "UPDATE",
                        new
                        {
                            person.FullName,
                            person.FatherName,
                            person.GovernmentId,
                            person.Gender,
                            person.CommunityId,
                            HasProfileImage = !string.IsNullOrEmpty(existingPerson.ProfileImagePath),
                            person.IsDeceased,
                            UpdatedFields = new[] {
                                "FullName", "FatherName", "GovernmentId", "ContactPhone", "Address",
                                "LandArea", "LandLocation", "PropertyType", "CommunityId", "DateOfBirth",
                                "Gender", "IsDeceased", "DateOfDeath", "KhasraNo", "RegisterNo",
                                "ItemNo", "DamagesDetails", "Remarks"
                            }
                        },
                        User.Identity?.Name ?? "System");

                    TempData["Success"] = $"Affected person '{person.FullName}' updated successfully!";
                    return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await AffectedPersonExists(person.PersonId))
                    {
                        TempData["Error"] = "Affected person not found. It may have been deleted by another user.";
                        return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError("", "An error occurred while saving. Please try again.");
                    System.Diagnostics.Debug.WriteLine($"Database update error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An unexpected error occurred. Please try again.");
                    System.Diagnostics.Debug.WriteLine($"Unexpected error: {ex.Message}");
                }
            }

            // If we got this far, something failed; redisplay form
            var communitiesList = await _db.Communities
                .Where(c => c.ProjectId == person.ProjectId)
                .ToListAsync();

            ViewBag.Communities = communitiesList;
            return View(person);
        }

        // GET: AffectedPeople/Delete/5
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person == null)
            {
                TempData["Error"] = "Affected person not found.";
                return RedirectToAction(nameof(Index), new { projectId = 0 });
            }

            return View(person);
        }

        // POST: AffectedPeople/Delete/5
        [HttpPost, ActionName("Delete")]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.AllowancePayments)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person != null)
            {
                // Check if person has allowance payments
                if (person.AllowancePayments?.Any() == true)
                {
                    TempData["Error"] = $"Cannot delete '{person.FullName}' because they have {person.AllowancePayments.Count} associated allowance payment(s). Please delete the payments first.";
                    return RedirectToAction(nameof(Index), new { projectId = person.ProjectId });
                }

                try
                {
                    // Delete profile image if exists
                    if (!string.IsNullOrEmpty(person.ProfileImagePath))
                    {
                        await _fileUploadService.DeleteProfileImageAsync(person.ProfileImagePath);
                    }

                    _db.AffectedPeople.Remove(person);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AffectedPerson", person.PersonId.ToString(), "DELETE",
                        new
                        {
                            person.FullName,
                            person.ProjectId,
                            person.CommunityId,
                            HadProfileImage = !string.IsNullOrEmpty(person.ProfileImagePath)
                        },
                        User.Identity?.Name ?? "System");

                    TempData["Success"] = $"Affected person '{person.FullName}' deleted successfully!";
                }
                catch (DbUpdateException ex)
                {
                    TempData["Error"] = $"An error occurred while deleting '{person.FullName}'. Please try again.";
                    System.Diagnostics.Debug.WriteLine($"Database delete error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = $"An unexpected error occurred while deleting '{person.FullName}'. Please try again.";
                    System.Diagnostics.Debug.WriteLine($"Unexpected delete error: {ex.Message}");
                }
            }
            else
            {
                TempData["Error"] = "Affected person not found.";
            }

            return RedirectToAction(nameof(Index), new { projectId = person?.ProjectId ?? 0 });
        }

        // GET: AffectedPeople/QuickView/5
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> QuickView(int id)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.PaymentStatus)
                .FirstOrDefaultAsync(p => p.PersonId == id);

            if (person == null)
            {
                return Json(new { success = false, message = "Person not found." });
            }

            var quickViewData = new
            {
                success = true,
                personId = person.PersonId,
                fullName = person.FullName,
                fatherName = person.FatherName ?? "N/A",
                governmentId = person.GovernmentId ?? "N/A",
                gender = person.Gender ?? "N/A",
                dateOfBirth = person.DateOfBirth?.ToString("MMM dd, yyyy") ?? "N/A",
                age = person.Age ?? "N/A",
                ageAtDeath = person.AgeAtDeath ?? "N/A",
                isDeceased = person.IsDeceased,
                dateOfDeath = person.DateOfDeath?.ToString("MMM dd, yyyy") ?? "N/A",
                contactPhone = person.ContactPhone ?? "N/A",
                address = person.Address ?? "N/A",
                landArea = person.LandArea?.ToString("F2") ?? "N/A",
                khasraNo = person.KhasraNo,
                propertyType = person.PropertyType ?? "N/A",
                landLocation = person.LandLocation ?? "N/A",
                communityName = person.Community?.Name ?? "N/A",
                projectName = person.Project?.Name ?? "N/A",
                profileImagePath = person.ProfileImagePath ?? "",
                registerNo = person.RegisterNo ?? "N/A",
                itemNo = person.ItemNo ?? "N/A",
                damagesDetails = person.DamagesDetails ?? "N/A",
                remarks = person.Remarks ?? "N/A",
                totalAllowances = person.TotalAllowances.ToString("C"),
                paidAmount = person.PaidAmount.ToString("C"),
                pendingAmount = person.PendingAmount.ToString("C"),
                paymentCount = person.GetAllowancePaymentCount(),
                status = person.Status,
                statusColor = person.GetStatusColor(),
                statusBadgeClass = person.GetStatusBadgeClass()
            };

            return Json(quickViewData);
        }

        // POST: AffectedPeople/ToggleDeceasedStatus/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> ToggleDeceasedStatus(int id, bool isDeceased, DateTime? dateOfDeath)
        {
            try
            {
                var person = await _db.AffectedPeople.FindAsync(id);
                if (person == null)
                {
                    return Json(new { success = false, message = "Person not found." });
                }

                person.IsDeceased = isDeceased;
                person.DateOfDeath = isDeceased ? dateOfDeath : null;

                // Validate date logic
                if (isDeceased && dateOfDeath.HasValue)
                {
                    if (person.DateOfBirth.HasValue && dateOfDeath.Value <= person.DateOfBirth.Value)
                    {
                        return Json(new { success = false, message = "Date of Death must be after Date of Birth." });
                    }

                    if (dateOfDeath.Value > DateTime.Today)
                    {
                        return Json(new { success = false, message = "Date of Death cannot be in the future." });
                    }
                }

                _db.AffectedPeople.Update(person);
                await _db.SaveChangesAsync();

                await _audit.LogAsync("AffectedPerson", person.PersonId.ToString(), "TOGGLE_DECEASED",
                    new
                    {
                        person.FullName,
                        IsDeceased = isDeceased,
                        DateOfDeath = dateOfDeath
                    },
                    User.Identity?.Name ?? "System");

                return Json(new
                {
                    success = true,
                    message = $"Person marked as {(isDeceased ? "deceased" : "active")} successfully.",
                    isDeceased = person.IsDeceased,
                    dateOfDeath = person.DateOfDeath?.ToString("MMM dd, yyyy") ?? "N/A",
                    ageAtDeath = person.AgeAtDeath ?? "N/A"
                });
            }
            catch (Exception ex)
            {
                // Use the exception variable to avoid warning
                System.Diagnostics.Debug.WriteLine($"ToggleDeceasedStatus error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred. Please try again." });
            }
        }

        // GET: AffectedPeople/ExportToCsv
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> ExportToCsv(int projectId, int? communityId = null)
        {
            var query = _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .Where(p => p.ProjectId == projectId);

            if (communityId.HasValue)
            {
                query = query.Where(p => p.CommunityId == communityId.Value);
            }

            var people = await query.OrderBy(p => p.FullName).ToListAsync();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("FullName,FatherName,CNIC,Gender,DateOfBirth,Age,IsDeceased,DateOfDeath,ContactPhone,Address,LandArea,KhasraNo,PropertyType,LandLocation,Community,RegisterNo,ItemNo,DamagesDetails,Remarks,TotalAllowances,PaidAmount,PendingAmount,PaymentCount");

            foreach (var person in people)
            {
                csv.AppendLine($"\"{person.FullName}\",\"{person.FatherName ?? "N/A"}\",\"{person.GovernmentId ?? "N/A"}\",\"{person.Gender ?? "N/A"}\",\"{person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "N/A"}\",\"{person.Age ?? "N/A"}\",\"{person.IsDeceased}\",\"{person.DateOfDeath?.ToString("yyyy-MM-dd") ?? "N/A"}\",\"{person.ContactPhone ?? "N/A"}\",\"{person.Address ?? "N/A"}\",\"{person.LandArea?.ToString("F2") ?? "N/A"}\",\"{person.KhasraNo}\",\"{person.PropertyType ?? "N/A"}\",\"{person.LandLocation ?? "N/A"}\",\"{person.Community?.Name ?? "N/A"}\",\"{person.RegisterNo ?? "N/A"}\",\"{person.ItemNo ?? "N/A"}\",\"{person.DamagesDetails ?? "N/A"}\",\"{person.Remarks ?? "N/A"}\",\"{person.TotalAllowances}\",\"{person.PaidAmount}\",\"{person.PendingAmount}\",\"{person.GetAllowancePaymentCount()}\"");
            }

            var project = await _db.Projects.FindAsync(projectId);
            var fileName = $"AffectedPeople_{(project?.Code ?? "Unknown")}_{DateTime.Now:yyyyMMddHHmmss}.csv";

            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
        }

        // GET: AffectedPeople/Search
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Search(string term, int projectId)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            {
                return Json(new { results = Array.Empty<object>() });
            }

            var people = await _db.AffectedPeople
                .Include(p => p.Community)
                .Where(p => p.ProjectId == projectId &&
                           (p.FullName.Contains(term) ||
                            (p.FatherName != null && p.FatherName.Contains(term)) ||
                            (p.GovernmentId != null && p.GovernmentId.Contains(term)) ||
                            p.KhasraNo.Contains(term)))
                .OrderBy(p => p.FullName)
                .Take(10)
                .Select(p => new
                {
                    id = p.PersonId,
                    text = $"{p.FullName} - {p.FatherName ?? "N/A"} - {p.GovernmentId ?? "N/A"}",
                    community = p.Community != null ? p.Community.Name : "Unknown",
                    isDeceased = p.IsDeceased
                })
                .ToListAsync();

            return Json(new { results = people });
        }

        // Helper method to check if person exists
        private async Task<bool> AffectedPersonExists(int id)
        {
            return await _db.AffectedPeople.AnyAsync(e => e.PersonId == id);
        }
    }
}