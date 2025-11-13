using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "ViewerOrAdmin")]
    public class ProfilesController : Controller
    {
        private readonly IProfileService _profileService;
        private readonly ResettlementDbContext _db;
        private readonly ILogger<ProfilesController> _logger;
        private readonly IAuditService _audit;

        public ProfilesController(
            IProfileService profileService,
            ResettlementDbContext db,
            ILogger<ProfilesController> logger,
            IAuditService audit)
        {
            _profileService = profileService;
            _db = db;
            _logger = logger;
            _audit = audit;
        }

        public async Task<IActionResult> Index()
        {
            var projects = await _db.Projects.OrderBy(p => p.Name).ToListAsync();
            ViewBag.Projects = projects;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Search(ProfileSearchFilter filter)
        {
            try
            {
                var results = await _profileService.SearchCombinedProfilesAsync(filter);
                return View("SearchResults", results);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching profiles");
                TempData["Error"] = "Error searching profiles. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> ViewProfile(int id)
        {
            try
            {
                var profile = await _profileService.GetPersonProfileAsync(id);
                if (profile == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Get voucher history for this person
                var voucherPayments = await _db.AllowancePayments
                    .Include(ap => ap.Voucher)
                    .Include(ap => ap.AllowanceType)
                    .Where(ap => ap.PersonId == id && !ap.IsDeleted && ap.Voucher != null)
                    .OrderByDescending(ap => ap.Voucher!.VoucherDate)
                    .ToListAsync();

                ViewBag.VoucherPayments = voucherPayments;
                ViewBag.TotalVouchers = voucherPayments.Select(ap => ap.VoucherId).Distinct().Count();

                return View(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing profile for ID: {PersonId}", id);
                TempData["Error"] = "Error loading profile.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> ViewLandOwnerProfile(int id)
        {
            try
            {
                var landOwner = await _db.ProjectLandOwners
                    .Include(p => p.Project)
                    .Include(p => p.PaymentStatus)
                    .FirstOrDefaultAsync(p => p.LandOwnerId == id);

                if (landOwner == null)
                {
                    TempData["Error"] = "Land owner profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View("LandOwnerProfile", landOwner);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing land owner profile for ID: {LandOwnerId}", id);
                TempData["Error"] = "Error loading land owner profile.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> ViewVoucherDetails(int voucherId)
        {
            try
            {
                var voucher = await _db.Vouchers
                    .Include(v => v.Project)
                    .Include(v => v.AllowanceType)
                    .Include(v => v.AllowancePayments!)
                        .ThenInclude(ap => ap.Person)
                    .FirstOrDefaultAsync(v => v.VoucherId == voucherId);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View("VoucherDetails", voucher);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing voucher details for ID: {VoucherId}", voucherId);
                TempData["Error"] = "Error loading voucher details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetProfileByCnic(string cnic)
        {
            try
            {
                if (string.IsNullOrEmpty(cnic))
                {
                    return Json(new { success = false, message = "CNIC is required" });
                }

                // First try Affected Person with enhanced data
                var affectedPerson = await _db.AffectedPeople
                    .Include(p => p.Project)
                    .Include(p => p.Community)
                    .FirstOrDefaultAsync(p => p.GovernmentId == cnic);

                if (affectedPerson != null)
                {
                    var profileData = new
                    {
                        id = affectedPerson.PersonId,
                        name = affectedPerson.FullName,
                        type = "AffectedPerson",
                        project = affectedPerson.Project?.Name,
                        location = $"{affectedPerson.Tehsil ?? "N/A"}, {affectedPerson.District ?? "N/A"}",
                        landArea = affectedPerson.LandArea?.ToString("F2") + " acres",
                        khasraNo = affectedPerson.KhasraNo
                    };

                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action("ViewProfile", new { id = affectedPerson.PersonId }),
                        profileData
                    });
                }

                // Then try Land Owner
                var landOwner = await _db.ProjectLandOwners
                    .Include(p => p.Project)
                    .FirstOrDefaultAsync(p => p.GovernmentId == cnic);

                if (landOwner != null)
                {
                    var profileData = new
                    {
                        id = landOwner.LandOwnerId,
                        name = landOwner.FullName,
                        type = "LandOwner",
                        project = landOwner.Project?.Name,
                        location = landOwner.LandLocation,
                        landArea = landOwner.LandArea.ToString("F2") + " acres",
                        landValue = landOwner.LandValue.ToString("N0")
                    };

                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action("ViewLandOwnerProfile", new { id = landOwner.LandOwnerId }),
                        profileData
                    });
                }

                return Json(new { success = false, message = "No profile found with this CNIC" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting profile by CNIC: {CNIC}", cnic);
                return Json(new { success = false, message = "Error retrieving profile" });
            }
        }

        public async Task<IActionResult> QuickSearch(string term)
        {
            try
            {
                if (string.IsNullOrEmpty(term) || term.Length < 3)
                {
                    return Json(new { success = false, message = "Please enter at least 3 characters" });
                }

                var filter = new ProfileSearchFilter { SearchTerm = term, ProfileType = "all" };
                var results = await _profileService.SearchCombinedProfilesAsync(filter);

                var data = results.Select(p => new
                {
                    id = p.Id,
                    name = p.FullName,
                    cnic = p.GovernmentId ?? "N/A",
                    community = p.Community?.Name ?? p.LandLocation ?? "Unknown",
                    project = p.Project?.Name ?? "Unknown",
                    profileType = p.ProfileType,
                    typeBadge = p.ProfileType == "LandOwner" ? "🏡 Land Owner" : "👤 Affected Person",
                    tehsil = p.Tehsil ?? "Not Specified",
                    district = p.District ?? "Not Specified",
                    village = p.Village ?? "Not Specified"
                }).ToList();

                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in quick search for term: {Term}", term);
                return Json(new { success = false, message = "Search error occurred" });
            }
        }

        public async Task<IActionResult> DownloadProfilePdf(int id)
        {
            try
            {
                var profile = await _profileService.GetPersonProfileAsync(id);
                if (profile == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                var pdfBytes = await _profileService.GenerateProfilePdfAsync(profile);
                if (pdfBytes == null || pdfBytes.Length == 0)
                {
                    TempData["Error"] = "Failed to generate PDF profile.";
                    return RedirectToAction(nameof(ViewProfile), new { id });
                }

                var fileName = $"{profile.Person.FullName.Replace(" ", "_")}_Profile_{DateTime.Now:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading profile PDF for ID: {PersonId}", id);
                TempData["Error"] = "Error generating PDF profile.";
                return RedirectToAction(nameof(ViewProfile), new { id });
            }
        }

        public async Task<IActionResult> DownloadLandOwnerProfilePdf(int id)
        {
            try
            {
                var landOwner = await _db.ProjectLandOwners
                    .Include(p => p.Project)
                    .Include(p => p.PaymentStatus)
                    .FirstOrDefaultAsync(p => p.LandOwnerId == id);

                if (landOwner == null)
                {
                    TempData["Error"] = "Land owner profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                var pdfBytes = await GenerateSimpleLandOwnerPdf(landOwner);
                var fileName = $"{landOwner.FullName.Replace(" ", "_")}_LandOwner_Profile_{DateTime.Now:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading land owner profile PDF for ID: {LandOwnerId}", id);
                TempData["Error"] = "Error generating land owner PDF profile.";
                return RedirectToAction(nameof(ViewLandOwnerProfile), new { id });
            }
        }

        public async Task<IActionResult> GetProfileStats()
        {
            try
            {
                var affectedPeopleCount = await _db.AffectedPeople.CountAsync();
                var landOwnersCount = await _db.ProjectLandOwners.CountAsync();
                var totalProfiles = affectedPeopleCount + landOwnersCount;

                // Get location statistics
                var tehsilStats = await _db.AffectedPeople
                    .Where(p => !string.IsNullOrEmpty(p.Tehsil))
                    .GroupBy(p => p.Tehsil)
                    .Select(g => new { Tehsil = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToListAsync();

                var districtStats = await _db.AffectedPeople
                    .Where(p => !string.IsNullOrEmpty(p.District))
                    .GroupBy(p => p.District)
                    .Select(g => new { District = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToListAsync();

                var stats = new
                {
                    totalProfiles,
                    affectedPeopleCount,
                    landOwnersCount,
                    tehsilStats,
                    districtStats,
                    lastUpdated = DateTime.UtcNow
                };

                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting profile statistics");
                return Json(new { success = false, message = "Error retrieving statistics" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportSearchResults(ProfileSearchFilter filter)
        {
            try
            {
                var results = await _profileService.SearchCombinedProfilesAsync(filter);
                var csvContent = GenerateCsvExport(results);
                var fileName = $"Profile_Search_Results_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                return File(System.Text.Encoding.UTF8.GetBytes(csvContent), "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting search results");
                TempData["Error"] = "Error exporting search results.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPaymentHistory(string profileType, int id)
        {
            try
            {
                if (profileType == "AffectedPerson")
                {
                    var payments = await _db.AllowancePayments
                        .Include(ap => ap.AllowanceType)
                        .Include(ap => ap.PaymentStatus)
                        .Include(ap => ap.Voucher)
                        .Where(ap => ap.PersonId == id && !ap.IsDeleted)
                        .OrderByDescending(ap => ap.CreatedAt)
                        .Select(ap => new
                        {
                            id = ap.PaymentId,
                            type = ap.AllowanceType!.Name,
                            amount = ap.Amount,
                            status = ap.PaymentStatus!.Name,
                            date = ap.PaymentDate.HasValue ? ap.PaymentDate.Value.ToString("yyyy-MM-dd") : "Not Set",
                            method = ap.PaymentMethod ?? "N/A",
                            remarks = ap.Remarks,
                            voucherNumber = ap.Voucher != null ? ap.Voucher.VoucherNumber : "N/A",
                            voucherDate = ap.Voucher != null ? ap.Voucher.VoucherDate.ToString("yyyy-MM-dd") : "N/A"
                        })
                        .ToListAsync();

                    return Json(new { success = true, data = payments });
                }
                else if (profileType == "LandOwner")
                {
                    var landOwner = await _db.ProjectLandOwners
                        .Include(p => p.PaymentStatus)
                        .FirstOrDefaultAsync(p => p.LandOwnerId == id);

                    if (landOwner != null)
                    {
                        var payment = new
                        {
                            type = "Land Compensation",
                            amount = landOwner.PaidAmount,
                            status = landOwner.PaymentStatus?.Name ?? "Pending",
                            date = landOwner.CreatedAt.ToString("yyyy-MM-dd"),
                            method = "Bank Transfer",
                            remarks = landOwner.Remarks,
                            voucherNumber = "N/A",
                            voucherDate = "N/A"
                        };

                        return Json(new { success = true, data = new[] { payment } });
                    }
                }

                return Json(new { success = false, message = "Profile not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment history for {ProfileType} ID: {Id}", profileType, id);
                return Json(new { success = false, message = "Error retrieving payment history" });
            }
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> UpdatePaymentStatus(UpdatePaymentStatusRequest request)
        {
            try
            {
                if (request.ProfileType == "AffectedPerson")
                {
                    var payment = await _db.AllowancePayments
                        .FirstOrDefaultAsync(ap => ap.PaymentId == request.PaymentId);

                    if (payment != null)
                    {
                        payment.PaymentStatusId = request.NewStatusId;
                        payment.Remarks = request.Remarks;
                        payment.PaymentDate = request.PaymentDate;

                        await _db.SaveChangesAsync();

                        await _audit.LogAsync("AllowancePayment", payment.PaymentId.ToString(), "UPDATE_STATUS",
                            new { OldStatus = payment.PaymentStatusId, NewStatus = request.NewStatusId },
                            User.Identity?.Name);

                        return Json(new { success = true, message = "Payment status updated successfully" });
                    }
                }
                else if (request.ProfileType == "LandOwner")
                {
                    var landOwner = await _db.ProjectLandOwners
                        .FirstOrDefaultAsync(p => p.LandOwnerId == request.ProfileId);

                    if (landOwner != null)
                    {
                        landOwner.PaymentStatusId = request.NewStatusId;
                        landOwner.PaidAmount = request.Amount ?? landOwner.PaidAmount;
                        landOwner.RemainingAmount = landOwner.LandValue - landOwner.PaidAmount;
                        landOwner.Remarks = request.Remarks;

                        await _db.SaveChangesAsync();

                        await _audit.LogAsync("ProjectLandOwner", landOwner.LandOwnerId.ToString(), "UPDATE_PAYMENT",
                            new { PaidAmount = landOwner.PaidAmount, Status = request.NewStatusId },
                            User.Identity?.Name);

                        return Json(new { success = true, message = "Land owner payment updated successfully" });
                    }
                }

                return Json(new { success = false, message = "Profile not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating payment status for {ProfileType}", request.ProfileType);
                return Json(new { success = false, message = "Error updating payment status" });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BulkUpdateProfiles([FromBody] BulkProfileUpdateRequest request)
        {
            try
            {
                if (request == null || request.ProfileIds == null || !request.ProfileIds.Any())
                {
                    return Json(new { success = false, message = "No profiles selected for update." });
                }

                var updatedCount = await ProcessBulkUpdate(request);

                return Json(new
                {
                    success = true,
                    message = $"Successfully updated {updatedCount} profiles.",
                    updatedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk profile update");
                return Json(new { success = false, message = "Error updating profiles." });
            }
        }

        public async Task<IActionResult> GetLocationStats(int projectId)
        {
            try
            {
                var locationStats = await _db.AffectedPeople
                    .Where(p => p.ProjectId == projectId)
                    .GroupBy(p => new { p.Tehsil, p.District })
                    .Select(g => new
                    {
                        Tehsil = g.Key.Tehsil ?? "Not Specified",
                        District = g.Key.District ?? "Not Specified",
                        Count = g.Count(),
                        TotalLandArea = g.Sum(p => p.LandArea) ?? 0,
                        AverageLandArea = g.Average(p => p.LandArea) ?? 0
                    })
                    .OrderByDescending(x => x.Count)
                    .ToListAsync();

                return Json(new { success = true, data = locationStats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting location stats for project: {ProjectId}", projectId);
                return Json(new { success = false, message = "Error retrieving location statistics" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportProfilesWithLocation(int projectId)
        {
            try
            {
                var affectedPeople = await _db.AffectedPeople
                    .Include(p => p.Project)
                    .Include(p => p.Community)
                    .Where(p => p.ProjectId == projectId)
                    .OrderBy(p => p.Tehsil)
                    .ThenBy(p => p.District)
                    .ThenBy(p => p.FullName)
                    .ToListAsync();

                var csvContent = GenerateLocationCsvExport(affectedPeople);
                var project = await _db.Projects.FindAsync(projectId);
                var fileName = $"Profiles_Location_Data_{project?.Code ?? "Unknown"}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(System.Text.Encoding.UTF8.GetBytes(csvContent), "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting profiles with location data for project: {ProjectId}", projectId);
                TempData["Error"] = "Error exporting profile data.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> GenerateComprehensiveReport(int id, string profileType = "AffectedPerson")
        {
            try
            {
                if (profileType == "AffectedPerson")
                {
                    var profile = await _profileService.GetPersonProfileAsync(id);
                    if (profile == null)
                    {
                        TempData["Error"] = "Profile not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    var voucherHistory = await _db.AllowancePayments
                        .Include(ap => ap.Voucher)
                        .Include(ap => ap.AllowanceType)
                        .Include(ap => ap.PaymentStatus)
                        .Where(ap => ap.PersonId == id && !ap.IsDeleted)
                        .OrderByDescending(ap => ap.CreatedAt)
                        .ToListAsync();

                    var comprehensiveData = new
                    {
                        Profile = profile,
                        VoucherHistory = voucherHistory,
                        TotalVouchers = voucherHistory.Select(ap => ap.VoucherId).Distinct().Count(),
                        LocationSummary = new
                        {
                            Tehsil = profile.Person.Tehsil,
                            District = profile.Person.District,
                            Village = profile.Person.Village,
                            Mauza = profile.Person.Mauza,
                            PatwariCircle = profile.Person.PatwariCircle,
                            FullLocation = profile.Person.FullLocation
                        }
                    };

                    ViewBag.ComprehensiveData = comprehensiveData;
                    return View("ComprehensiveProfileReport", comprehensiveData);
                }
                else
                {
                    var landOwner = await _db.ProjectLandOwners
                        .Include(p => p.Project)
                        .Include(p => p.PaymentStatus)
                        .FirstOrDefaultAsync(p => p.LandOwnerId == id);

                    if (landOwner == null)
                    {
                        TempData["Error"] = "Land owner profile not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    return View("ComprehensiveLandOwnerReport", landOwner);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating comprehensive report for {ProfileType} ID: {Id}", profileType, id);
                TempData["Error"] = "Error generating comprehensive report.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> GetVoucherSummary(int personId)
        {
            try
            {
                var voucherSummary = await _db.AllowancePayments
                    .Include(ap => ap.Voucher)
                    .Include(ap => ap.AllowanceType)
                    .Where(ap => ap.PersonId == personId && !ap.IsDeleted && ap.Voucher != null)
                    .GroupBy(ap => ap.Voucher!.VoucherId)
                    .Select(g => new
                    {
                        VoucherId = g.Key,
                        VoucherNumber = g.First().Voucher!.VoucherNumber,
                        VoucherDate = g.First().Voucher!.VoucherDate,
                        TotalAmount = g.Sum(ap => ap.Amount),
                        AllowanceTypes = g.Select(ap => ap.AllowanceType!.Name).Distinct().ToList(),
                        PaymentCount = g.Count()
                    })
                    .OrderByDescending(v => v.VoucherDate)
                    .ToListAsync();

                return Json(new { success = true, data = voucherSummary });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting voucher summary for person ID: {PersonId}", personId);
                return Json(new { success = false, message = "Error retrieving voucher summary" });
            }
        }

        // Helper Methods
        private async Task<byte[]> GenerateSimpleLandOwnerPdf(ProjectLandOwner landOwner)
        {
            var simplePdfContent = $@"
                LAND OWNER PROFILE
                ==================
                
                Name: {landOwner.FullName}
                Father Name: {landOwner.FatherName}
                CNIC: {landOwner.GovernmentId}
                Contact: {landOwner.ContactPhone}
                Address: {landOwner.Address}
                
                Land Details:
                - Area: {landOwner.LandArea} Acres
                - Location: {landOwner.LandLocation}
                - Type: {landOwner.LandType}
                - Value: Rs. {landOwner.LandValue:N0}
                
                Payment Information:
                - Paid: Rs. {landOwner.PaidAmount:N0}
                - Remaining: Rs. {landOwner.RemainingAmount:N0}
                - Status: {landOwner.PaymentStatus?.Name}
                
                Project: {landOwner.Project?.Name}
                Created: {landOwner.CreatedAt:yyyy-MM-dd}
                Remarks: {landOwner.Remarks}
            ";

            return await Task.FromResult(System.Text.Encoding.UTF8.GetBytes(simplePdfContent));
        }

        private string GenerateCsvExport(List<CombinedProfileResult> results)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Profile Type,Full Name,Father Name,CNIC,Contact,Project,Land Area,Property Type,Land Value,Paid Amount,Remaining Amount,Payment Status,Created Date,Tehsil,District,Village");

            foreach (var profile in results)
            {
                csv.AppendLine($"\"{profile.ProfileType}\"," +
                              $"\"{profile.FullName}\"," +
                              $"\"{profile.FatherName ?? "N/A"}\"," +
                              $"\"{profile.GovernmentId ?? "N/A"}\"," +
                              $"\"{profile.ContactPhone ?? "N/A"}\"," +
                              $"\"{profile.Project?.Name ?? "N/A"}\"," +
                              $"\"{profile.LandArea?.ToString("F2") ?? "N/A"}\"," +
                              $"\"{profile.PropertyType ?? "N/A"}\"," +
                              $"\"{profile.LandValue?.ToString("N0") ?? "N/A"}\"," +
                              $"\"{profile.PaidAmount?.ToString("N0") ?? "N/A"}\"," +
                              $"\"{profile.RemainingAmount?.ToString("N0") ?? "N/A"}\"," +
                              $"\"{profile.PaymentStatus?.Name ?? "N/A"}\"," +
                              $"\"{profile.CreatedAt:yyyy-MM-dd}\"," +
                              $"\"{profile.Tehsil ?? "N/A"}\"," +
                              $"\"{profile.District ?? "N/A"}\"," +
                              $"\"{profile.Village ?? "N/A"}\"");
            }

            return csv.ToString();
        }

        private string GenerateLocationCsvExport(List<AffectedPerson> people)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Tehsil,District,Village,Mauza,PatwariCircle,Full Name,Father Name,CNIC,Contact,Land Area,Khasra No,Property Type,Community,Project,Status");

            foreach (var person in people)
            {
                csv.AppendLine(
                    $"\"{person.Tehsil ?? "N/A"}\"," +
                    $"\"{person.District ?? "N/A"}\"," +
                    $"\"{person.Village ?? "N/A"}\"," +
                    $"\"{person.Mauza ?? "N/A"}\"," +
                    $"\"{person.PatwariCircle ?? "N/A"}\"," +
                    $"\"{person.FullName}\"," +
                    $"\"{person.FatherName ?? "N/A"}\"," +
                    $"\"{person.GovernmentId ?? "N/A"}\"," +
                    $"\"{person.ContactPhone ?? "N/A"}\"," +
                    $"\"{person.LandArea?.ToString("F2") ?? "N/A"}\"," +
                    $"\"{person.KhasraNo}\"," +
                    $"\"{person.PropertyType ?? "N/A"}\"," +
                    $"\"{person.Community?.Name ?? "N/A"}\"," +
                    $"\"{person.Project?.Name ?? "N/A"}\"," +
                    $"\"{(person.IsDeceased ? "Deceased" : "Active")}\""
                );
            }

            return csv.ToString();
        }

        private async Task<int> ProcessBulkUpdate(BulkProfileUpdateRequest request)
        {
            var updatedCount = 0;

            if (request.UpdateType == "status" && !string.IsNullOrEmpty(request.NewStatus))
            {
                if (request.ProfileIds.Any(id => id.StartsWith("A_")))
                {
                    var affectedIds = request.ProfileIds
                        .Where(id => id.StartsWith("A_"))
                        .Select(id => int.Parse(id.Substring(2)))
                        .ToList();

                    // Update affected people logic
                    var affectedPeople = await _db.AffectedPeople
                        .Where(p => affectedIds.Contains(p.PersonId))
                        .ToListAsync();

                    foreach (var person in affectedPeople)
                    {
                        // Implement update logic
                        person.Remarks = request.Remarks;
                        updatedCount++;
                    }
                }

                if (request.ProfileIds.Any(id => id.StartsWith("L_")))
                {
                    var landOwnerIds = request.ProfileIds
                        .Where(id => id.StartsWith("L_"))
                        .Select(id => int.Parse(id.Substring(2)))
                        .ToList();

                    // Update land owners logic
                    var landOwners = await _db.ProjectLandOwners
                        .Where(p => landOwnerIds.Contains(p.LandOwnerId))
                        .ToListAsync();

                    foreach (var landOwner in landOwners)
                    {
                        // Implement update logic
                        landOwner.Remarks = request.Remarks;
                        updatedCount++;
                    }
                }
            }

            await _db.SaveChangesAsync();
            return updatedCount;
        }
    }

    // Supporting classes
    public class BulkProfileUpdateRequest
    {
        public List<string> ProfileIds { get; set; } = new();
        public string UpdateType { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
    }

    public class UpdatePaymentStatusRequest
    {
        public string ProfileType { get; set; } = string.Empty;
        public int ProfileId { get; set; }
        public int? PaymentId { get; set; }
        public int NewStatusId { get; set; }
        public decimal? Amount { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string? Remarks { get; set; }
    }
}