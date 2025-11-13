using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using System.Text;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class VouchersController : Controller
    {
        private readonly ResettlementDbContext _context;
        private readonly ILogger<VouchersController> _logger;

        public VouchersController(ResettlementDbContext context, ILogger<VouchersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [Authorize(Policy = "ViewOnly")]
        public async Task<IActionResult> Index()
        {
            await LoadViewData();
            return View();
        }

        // POST: Vouchers/GetAffectedPersons
        [HttpPost]
        [Authorize(Policy = "ViewOnly")]
        public async Task<IActionResult> GetAffectedPersons(int projectId)
        {
            var persons = await _context.AffectedPeople
                .Include(p => p.Community)
                .Where(p => p.ProjectId == projectId && !p.IsDeceased)
                .OrderBy(p => p.FullName)
                .Select(p => new VoucherPerson
                {
                    PersonId = p.PersonId,
                    FullName = p.FullName,
                    FatherName = p.FatherName,
                    GovernmentId = p.GovernmentId,
                    RegisterNo = p.RegisterNo,
                    ItemNo = p.ItemNo,
                    KhasraNo = p.KhasraNo,
                    LandArea = p.LandArea,
                    LandLocation = p.LandLocation,
                    PropertyType = p.PropertyType,
                    Community = p.Community,
                    // ADD THESE LOCATION MAPPINGS:
                    Tehsil = p.Tehsil,
                    District = p.District,
                    Village = p.Village,
                    Mauza = p.Mauza,
                    PatwariCircle = p.PatwariCircle
                })
                .ToListAsync();

            return Json(new { success = true, persons });
        }

        // POST: Vouchers/PreviewVouchers
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> PreviewVouchers(VoucherFilter filter)
        {
            try
            {
                if (filter.SelectedPersonIds == null || !filter.SelectedPersonIds.Any())
                {
                    return Json(new { success = false, message = "Please select at least one affected person." });
                }

                var voucherData = await GenerateVoucherData(filter);
                var allowanceTypes = await _context.AllowanceTypes
                    .Where(at => at.ProjectId == filter.ProjectId)
                    .ToListAsync();

                var previewModel = new VoucherPreviewModel
                {
                    VoucherData = voucherData,
                    AllowanceTypes = allowanceTypes
                };

                return View("VoucherPreview", previewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error previewing vouchers");
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
        // GET: Vouchers/DeletedVouchers
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> DeletedVouchers()
        {
            var deletedVouchers = await _context.Vouchers
                .Include(v => v.Project)
                .Include(v => v.AllowanceType)
                .Where(v => v.Status == "Deleted") // Only show deleted vouchers
                .OrderByDescending(v => v.UpdatedAt) // Order by when they were deleted
                .ToListAsync();

            return View(deletedVouchers);
        }
        // POST: Vouchers/RestoreVoucher/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreVoucher(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.AllowancePayments)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(DeletedVouchers));
                }

                // Check if voucher is already active
                if (voucher.Status != "Deleted")
                {
                    TempData["Error"] = "Voucher is not deleted.";
                    return RedirectToAction(nameof(DeletedVouchers));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Restore voucher status
                    voucher.Status = "Generated"; // Or "Draft" depending on your workflow
                    voucher.UpdatedAt = DateTime.UtcNow;
                    _context.Vouchers.Update(voucher);

                    // Restore associated payments
                    if (voucher.AllowancePayments != null)
                    {
                        foreach (var payment in voucher.AllowancePayments.Where(ap => ap.IsDeleted))
                        {
                            payment.IsDeleted = false;
                            payment.UpdatedAt = DateTime.UtcNow;
                            _context.AllowancePayments.Update(payment);
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = $"Voucher {voucher.VoucherNumber} restored successfully!";
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error restoring voucher transaction: {VoucherId}", id);
                    TempData["Error"] = "Error restoring voucher. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring voucher: {VoucherId}", id);
                TempData["Error"] = "Error restoring voucher. Please try again.";
            }

            return RedirectToAction(nameof(DeletedVouchers));
        }

        // POST: Vouchers/PermanentDeleteVoucher/5
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PermanentDeleteVoucher(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.AllowancePayments)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(DeletedVouchers));
                }

                // Double check that voucher is actually deleted
                if (voucher.Status != "Deleted")
                {
                    TempData["Error"] = "Only deleted vouchers can be permanently deleted.";
                    return RedirectToAction(nameof(DeletedVouchers));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Permanently delete associated payments
                    if (voucher.AllowancePayments?.Any() == true)
                    {
                        _context.AllowancePayments.RemoveRange(voucher.AllowancePayments);
                    }

                    // Permanently delete the voucher
                    _context.Vouchers.Remove(voucher);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = $"Voucher {voucher.VoucherNumber} permanently deleted!";
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error permanently deleting voucher transaction: {VoucherId}", id);
                    TempData["Error"] = "Error permanently deleting voucher. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error permanently deleting voucher: {VoucherId}", id);
                TempData["Error"] = "Error permanently deleting voucher. Please try again.";
            }

            return RedirectToAction(nameof(DeletedVouchers));
        }
        // POST: Vouchers/SaveVouchers
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> SaveVouchers([FromBody] VoucherSaveRequest request)
        {
            try
            {
                if (request.Persons == null || !request.Persons.Any())
                {
                    return Json(new { success = false, message = "No persons data provided." });
                }

                var paymentStatus = await _context.PaymentStatuses.FirstOrDefaultAsync(ps => ps.Name == "Paid");
                if (paymentStatus == null)
                {
                    return Json(new { success = false, message = "Payment status 'Paid' not found." });
                }

                var allowanceType = await _context.AllowanceTypes.FindAsync(request.AllowanceTypeId);
                if (allowanceType == null)
                {
                    return Json(new { success = false, message = "Allowance type not found." });
                }

                var createdPayments = new List<AllowancePayment>();

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Generate voucher number
                    var voucherNumber = $"VOUCH-{request.ProjectId}-{DateTime.Now:yyyyMMddHHmmss}";

                    // Create voucher record
                    var voucher = new Voucher
                    {
                        VoucherNumber = voucherNumber,
                        ProjectId = request.ProjectId,
                        AllowanceTypeId = request.AllowanceTypeId,
                        VoucherType = "Individual",
                        Status = "Generated",
                        TotalPersons = request.Persons.Count,
                        TotalAmount = request.Persons.Sum(p => p.Amount),
                        VoucherDate = request.VoucherDate,
                        Remarks = request.GeneralRemarks,
                        CompanyName = request.CompanyName,
                        VoucherTitle = request.VoucherTitle,
                        ProjectInfo = request.ProjectInfo,
                        ApprovalInfo1 = request.ApprovalInfo1,
                        ApprovalInfo2 = request.ApprovalInfo2,
                        ApprovalInfo3 = request.ApprovalInfo3,
                        Tehsil = request.Tehsil,
                        District = request.District,
                        PreparedBy = request.PreparedBy,
                        CheckedBy = request.CheckedBy,
                        ApprovedBy = request.ApprovedBy,
                        AuthorizedBy = request.AuthorizedBy,
                        CreatedBy = User.Identity?.Name,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    _context.Vouchers.Add(voucher);
                    await _context.SaveChangesAsync(); // Save to get VoucherId

                    foreach (var person in request.Persons)
                    {
                        // Create allowance payment
                        var payment = new AllowancePayment
                        {
                            PersonId = person.PersonId,
                            AllowanceTypeId = request.AllowanceTypeId,
                            ProjectId = request.ProjectId,
                            VoucherId = voucher.VoucherId, // Link to voucher
                            Amount = person.Amount,
                            RatePerAcre = person.LandArea > 0 ? person.Amount / person.LandArea.Value : 0,
                            TotalLandArea = person.LandArea ?? 0,
                            Currency = "PKR",
                            PaymentStatusId = paymentStatus.PaymentStatusId,
                            Remarks = person.Remarks,
                            ChequeNumber = person.ChequeNumber,
                            ChequeDate = person.ChequeDate,
                            PaymentDate = request.VoucherDate,
                            ReceivingDate = request.VoucherDate,
                            PaymentMethod = person.PaymentMethod,
                            BankName = "Bank",
                            CreatedBy = User.Identity?.Name,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,
                            IsDeleted = false
                        };

                        _context.AllowancePayments.Add(payment);
                        createdPayments.Add(payment);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    // Generate vouchers after saving
                    var filter = new VoucherFilter
                    {
                        ProjectId = request.ProjectId,
                        SelectedPersonIds = request.Persons.Select(p => p.PersonId).ToList(),
                        AllowanceTypeId = request.AllowanceTypeId,
                        VoucherDate = request.VoucherDate
                    };

                    var voucherData = await GenerateVoucherData(filter);
                    var htmlContent = GenerateIndividualVouchersHtml(voucherData);
                    var bytes = Encoding.UTF8.GetBytes(htmlContent);

                    return Json(new
                    {
                        success = true,
                        message = $"{createdPayments.Count} vouchers created successfully!",
                        paymentCount = createdPayments.Count,
                        fileContent = Convert.ToBase64String(bytes),
                        fileName = $"Payment_Vouchers_{DateTime.Now:yyyyMMddHHmmss}.html",
                        voucherId = voucher.VoucherId
                    });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error saving vouchers transaction");
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving vouchers");
                return Json(new { success = false, message = $"Error saving vouchers: {ex.Message}" });
            }
        }

        // GET: Vouchers/DownloadVouchers
        [Authorize(Policy = "ViewerOrAdmin")]
        public IActionResult DownloadVouchers(string fileContent, string fileName)
        {
            try
            {
                var bytes = Convert.FromBase64String(fileContent);
                return File(bytes, "text/html", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error downloading vouchers: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // GET: Vouchers/VoucherList
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> VoucherList()
        {
            var vouchers = await _context.Vouchers
                .Include(v => v.Project)
                .Include(v => v.AllowanceType)
                .Where(v => v.Status != "Deleted") // Filter out deleted vouchers
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            return View(vouchers);
        }

        // GET: Vouchers/Edit/{id}
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.Project)
                    .Include(v => v.AllowanceType)
                    .Include(v => v.AllowancePayments!)
                        .ThenInclude(ap => ap.Person!)
                            .ThenInclude(p => p.Community)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(Index));
                }

                var model = new EditableVoucherModel
                {
                    VoucherId = voucher.VoucherId,
                    ProjectId = voucher.ProjectId,
                    AllowanceTypeId = voucher.AllowanceTypeId ?? 0,
                    VoucherDate = voucher.VoucherDate,
                    VoucherType = voucher.VoucherType,
                    GeneralRemarks = voucher.Remarks,
                    CompanyName = voucher.CompanyName ?? "National Grid Company (NGC) of Pakistan Limited (Formerly NTDC)",
                    VoucherTitle = voucher.VoucherTitle ?? "Individual Payment Voucher for Payment to be made on account of Resettlement Allowances under Resettlement Action Plan of 765kV Islamabad West Grid Station",
                    ProjectInfo = voucher.ProjectInfo ?? "Data Transmission Line Project - 765kV Islamabad West Grid Station",
                    ApprovalInfo1 = voucher.ApprovalInfo1 ?? "Approved by BOD NTDC vide Company Secretary Notification No. NTDC/CS/3098-4000 dated 27.03.2023.",
                    ApprovalInfo2 = voucher.ApprovalInfo2 ?? "Approval of RAP by the World Bank vide email dated 04.02.2022.",
                    ApprovalInfo3 = voucher.ApprovalInfo3 ?? "Committee constituted by the GM PUN NTDC vide CERP/DPM/JDTLB/2014/7 dated 13.02.2023 for payments/disturbement of RAP Allowances.",
                    Tehsil = voucher.Tehsil ?? "Ealeh Jang",
                    District = voucher.District ?? "Attock",
                    PreparedBy = voucher.PreparedBy,
                    CheckedBy = voucher.CheckedBy,
                    ApprovedBy = voucher.ApprovedBy,
                    AuthorizedBy = voucher.AuthorizedBy,
                    Persons = voucher.AllowancePayments?
                    .Where(ap => !ap.IsDeleted)
                    .Select(ap => new EditableVoucherPerson
                    {
                        PersonId = ap.PersonId,
                        PaymentId = ap.PaymentId,
                        FullName = ap.Person?.FullName ?? "Unknown",
                        FatherName = ap.Person?.FatherName,
                        GovernmentId = ap.Person?.GovernmentId,
                        RegisterNo = ap.Person?.RegisterNo,
                        ItemNo = ap.Person?.ItemNo,
                        KhasraNo = ap.Person?.KhasraNo ?? "Unknown",
                        LandArea = ap.Person?.LandArea,
                        LandLocation = ap.Person?.LandLocation,
                        PropertyType = ap.Person?.PropertyType,
                        Community = ap.Person?.Community,
                        // ADD THESE LOCATION MAPPINGS:
                        Tehsil = ap.Person?.Tehsil,
                        District = ap.Person?.District,
                        Village = ap.Person?.Village,
                        Mauza = ap.Person?.Mauza,
                        PatwariCircle = ap.Person?.PatwariCircle,
                        Amount = ap.Amount,
                        ChequeNumber = ap.ChequeNumber,
                        ChequeDate = ap.ChequeDate,
                        PaymentMethod = ap.PaymentMethod ?? "Cheque",
                        Remarks = ap.Remarks,
                        RegisterItemNo = ap.Person?.RegisterNo,
                        AffectedLandStructure = "Land",
                        RapAllowanceDetail = ap.AllowanceType?.Name,
                        AllowanceTypeId = ap.AllowanceTypeId,
                        IsSelected = true
                    }).ToList() ?? new List<EditableVoucherPerson>()
                };

                await LoadViewData();
                ViewBag.IsEditMode = true;
                ViewBag.VoucherNumber = voucher.VoucherNumber;

                return View("EditVoucher", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading voucher for editing: {VoucherId}", id);
                TempData["Error"] = "Error loading voucher for editing.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Vouchers/Edit/{id}
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditableVoucherModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await LoadViewData();
                    ViewBag.IsEditMode = true;
                    return View("EditVoucher", model);
                }

                var voucher = await _context.Vouchers
                    .Include(v => v.AllowancePayments)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(Index));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Update voucher header information
                    voucher.VoucherDate = model.VoucherDate;
                    voucher.Remarks = model.GeneralRemarks;
                    voucher.CompanyName = model.CompanyName;
                    voucher.VoucherTitle = model.VoucherTitle;
                    voucher.ProjectInfo = model.ProjectInfo;
                    voucher.ApprovalInfo1 = model.ApprovalInfo1;
                    voucher.ApprovalInfo2 = model.ApprovalInfo2;
                    voucher.ApprovalInfo3 = model.ApprovalInfo3;
                    voucher.Tehsil = model.Tehsil;
                    voucher.District = model.District;
                    voucher.PreparedBy = model.PreparedBy;
                    voucher.CheckedBy = model.CheckedBy;
                    voucher.ApprovedBy = model.ApprovedBy;
                    voucher.AuthorizedBy = model.AuthorizedBy;
                    voucher.UpdatedAt = DateTime.UtcNow;
                    voucher.Status = "Edited";

                    // Update allowance payments
                    if (voucher.AllowancePayments != null)
                    {
                        foreach (var person in model.Persons.Where(p => p.IsSelected))
                        {
                            var payment = voucher.AllowancePayments
                                .FirstOrDefault(ap => ap.PaymentId == person.PaymentId && !ap.IsDeleted);

                            if (payment != null)
                            {
                                payment.Amount = person.Amount;
                                payment.ChequeNumber = person.ChequeNumber;
                                payment.ChequeDate = person.ChequeDate;
                                payment.PaymentMethod = person.PaymentMethod;
                                payment.Remarks = person.Remarks;
                                payment.UpdatedAt = DateTime.UtcNow;
                            }
                        }
                    }

                    // Update totals
                    voucher.UpdateTotals();

                    _context.Vouchers.Update(voucher);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = "Voucher updated successfully!";
                    return RedirectToAction(nameof(Preview), new { id = voucher.VoucherId });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error updating voucher transaction: {VoucherId}", id);
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating voucher: {VoucherId}", id);
                TempData["Error"] = "Error updating voucher.";
                await LoadViewData();
                ViewBag.IsEditMode = true;
                return View("EditVoucher", model);
            }
        }

        // GET: Vouchers/Preview/{id}
        [Authorize(Policy = "ViewOnly")]
        public async Task<IActionResult> Preview(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.Project)
                    .Include(v => v.AllowanceType)
                    .Include(v => v.AllowancePayments!)
                        .ThenInclude(ap => ap.Person!)
                            .ThenInclude(p => p.Community)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(Index));
                }

                var voucherData = new VoucherData
                {
                    Persons = voucher.AllowancePayments?
                    .Where(ap => !ap.IsDeleted)
                    .Select(ap => new VoucherPerson
                    {
                        PersonId = ap.PersonId,
                        PaymentId = ap.PaymentId,
                        FullName = ap.Person?.FullName ?? "Unknown",
                        FatherName = ap.Person?.FatherName,
                        GovernmentId = ap.Person?.GovernmentId,
                        RegisterNo = ap.Person?.RegisterNo,
                        ItemNo = ap.Person?.ItemNo,
                        KhasraNo = ap.Person?.KhasraNo ?? "Unknown",
                        LandArea = ap.Person?.LandArea,
                        LandLocation = ap.Person?.LandLocation,
                        PropertyType = ap.Person?.PropertyType,
                        Community = ap.Person?.Community,
                        // ADD THESE LOCATION MAPPINGS:
                        Tehsil = ap.Person?.Tehsil,
                        District = ap.Person?.District,
                        Village = ap.Person?.Village,
                        Mauza = ap.Person?.Mauza,
                        PatwariCircle = ap.Person?.PatwariCircle,
                        Amount = ap.Amount,
                        ChequeNumber = ap.ChequeNumber,
                        ChequeDate = ap.ChequeDate,
                        PaymentMethod = ap.PaymentMethod ?? "Cheque",
                        Remarks = ap.Remarks,
                        RegisterItemNo = ap.Person?.RegisterNo,
                        AffectedLandStructure = "Land",
                        RapAllowanceDetail = ap.AllowanceType?.Name,
                        AllowanceTypeId = ap.AllowanceTypeId,
                        IsSelected = true
                        }).ToList() ?? new List<VoucherPerson>(),
                    Project = voucher.Project,
                    AllowanceType = voucher.AllowanceType,
                    ExistingVoucher = voucher,
                    Filter = new VoucherFilter
                    {
                        ProjectId = voucher.ProjectId,
                        AllowanceTypeId = voucher.AllowanceTypeId,
                        VoucherDate = voucher.VoucherDate
                    }
                };

                var allowanceTypes = await _context.AllowanceTypes
                    .Where(at => at.ProjectId == voucher.ProjectId)
                    .ToListAsync();

                var previewModel = new VoucherPreviewModel
                {
                    VoucherData = voucherData,
                    AllowanceTypes = allowanceTypes,
                    Voucher = voucher,
                    IsEditMode = true,
                    EditAction = "edit"
                };

                return View("VoucherPreview", previewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error previewing voucher: {VoucherId}", id);
                TempData["Error"] = "Error loading voucher preview.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Vouchers/DownloadVoucher/{id}
        [Authorize(Policy = "ViewOnly")]
        public async Task<IActionResult> DownloadVoucher(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.Project)
                    .Include(v => v.AllowanceType)
                    .Include(v => v.AllowancePayments!)
                        .ThenInclude(ap => ap.Person!)
                            .ThenInclude(p => p.Community)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(VoucherList));
                }

                var voucherData = new VoucherData
                {
                    Persons = voucher.AllowancePayments?
                        .Where(ap => !ap.IsDeleted)
                        .Select(ap => new VoucherPerson
                        {
                            PersonId = ap.PersonId,
                            PaymentId = ap.PaymentId,
                            FullName = ap.Person?.FullName ?? "Unknown",
                            FatherName = ap.Person?.FatherName,
                            GovernmentId = ap.Person?.GovernmentId,
                            RegisterNo = ap.Person?.RegisterNo,
                            ItemNo = ap.Person?.ItemNo,
                            KhasraNo = ap.Person?.KhasraNo ?? "Unknown",
                            LandArea = ap.Person?.LandArea,
                            LandLocation = ap.Person?.LandLocation,
                            PropertyType = ap.Person?.PropertyType,
                            Community = ap.Person?.Community,
                            Amount = ap.Amount,
                            ChequeNumber = ap.ChequeNumber,
                            ChequeDate = ap.ChequeDate,
                            PaymentMethod = ap.PaymentMethod ?? "Cheque",
                            Remarks = ap.Remarks,
                            RegisterItemNo = ap.Person?.RegisterNo,
                            AffectedLandStructure = "Land",
                            RapAllowanceDetail = ap.AllowanceType?.Name,
                            AllowanceTypeId = ap.AllowanceTypeId,
                            IsSelected = true
                        }).ToList() ?? new List<VoucherPerson>(),
                    Project = voucher.Project,
                    AllowanceType = voucher.AllowanceType,
                    ExistingVoucher = voucher,
                    Filter = new VoucherFilter
                    {
                        ProjectId = voucher.ProjectId,
                        AllowanceTypeId = voucher.AllowanceTypeId,
                        VoucherDate = voucher.VoucherDate
                    }
                };

                var htmlContent = GenerateIndividualVouchersHtml(voucherData);
                var bytes = Encoding.UTF8.GetBytes(htmlContent);
                var fileName = $"Voucher_{voucher.VoucherNumber}_{DateTime.Now:yyyyMMddHHmmss}.html";

                return File(bytes, "text/html", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading voucher: {VoucherId}", id);
                TempData["Error"] = "Error downloading voucher.";
                return RedirectToAction(nameof(VoucherList));
            }
        }

        // POST: Vouchers/Delete/{id}
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var voucher = await _context.Vouchers
                    .Include(v => v.AllowancePayments)
                    .FirstOrDefaultAsync(v => v.VoucherId == id);

                if (voucher == null)
                {
                    TempData["Error"] = "Voucher not found.";
                    return RedirectToAction(nameof(VoucherList));
                }

                // Check if voucher is already deleted
                if (voucher.Status == "Deleted")
                {
                    TempData["Error"] = "Voucher is already deleted.";
                    return RedirectToAction(nameof(VoucherList));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Soft delete associated payments
                    if (voucher.AllowancePayments != null)
                    {
                        foreach (var payment in voucher.AllowancePayments.Where(ap => !ap.IsDeleted))
                        {
                            payment.IsDeleted = true;
                            payment.UpdatedAt = DateTime.UtcNow;
                            _context.AllowancePayments.Update(payment);
                        }
                    }

                    // Soft delete voucher
                    voucher.Status = "Deleted";
                    voucher.UpdatedAt = DateTime.UtcNow;
                    _context.Vouchers.Update(voucher);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = $"Voucher {voucher.VoucherNumber} deleted successfully!";
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error deleting voucher transaction: {VoucherId}", id);
                    TempData["Error"] = "Error deleting voucher. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting voucher: {VoucherId}", id);
                TempData["Error"] = "Error deleting voucher. Please try again.";
            }

            return RedirectToAction(nameof(VoucherList));
        }

        private async Task<VoucherData> GenerateVoucherData(VoucherFilter filter)
        {
            var persons = await _context.AffectedPeople
                .Include(p => p.Community)
                .Where(p => filter.SelectedPersonIds.Contains(p.PersonId))
                .Select(p => new VoucherPerson
                {
                    PersonId = p.PersonId,
                    FullName = p.FullName,
                    FatherName = p.FatherName,
                    GovernmentId = p.GovernmentId,
                    RegisterNo = p.RegisterNo,
                    ItemNo = p.ItemNo,
                    KhasraNo = p.KhasraNo,
                    LandArea = p.LandArea,
                    LandLocation = p.LandLocation,
                    PropertyType = p.PropertyType,
                    Community = p.Community,
                    // ADD THESE LOCATION MAPPINGS:
                    Tehsil = p.Tehsil,
                    District = p.District,
                    Village = p.Village,
                    Mauza = p.Mauza,
                    PatwariCircle = p.PatwariCircle,
                    AllowanceTypeId = filter.AllowanceTypeId ?? 0,
                    Amount = 0, // Will be set in the preview
                    PaymentMethod = "Cheque"
                })
                .ToListAsync();

            var project = await _context.Projects.FindAsync(filter.ProjectId);
            var allowanceType = filter.AllowanceTypeId.HasValue
                ? await _context.AllowanceTypes.FindAsync(filter.AllowanceTypeId.Value)
                : null;

            return new VoucherData
            {
                Persons = persons,
                Project = project,
                AllowanceType = allowanceType,
                Filter = filter
            };
        }

        private string GenerateIndividualVouchersHtml(VoucherData voucherData)
        {
            var htmlContent = new StringBuilder();

            foreach (var person in voucherData.Persons)
            {
                htmlContent.AppendLine(GenerateIndividualVoucherHtml(person, voucherData.Project!, voucherData.AllowanceType!, voucherData.ExistingVoucher));
                htmlContent.AppendLine("<div style='page-break-after: always;'></div>");
            }

            return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ 
            font-family: Arial, sans-serif; 
            margin: 20px; 
            font-size: 14px;
        }}
        .voucher-container {{
            border: 2px solid #000;
            padding: 20px;
            margin-bottom: 30px;
            page-break-inside: avoid;
        }}
        .header {{
            display: flex;
            align-items: center;
            margin-bottom: 20px;
            border-bottom: 2px solid #000;
            padding-bottom: 10px;
        }}
        .logo {{
            width: 80px;
            height: 80px;
            margin-right: 20px;
        }}
        .header-content {{
            flex: 1;
        }}
        .company-name {{
            font-size: 18px;
            font-weight: bold;
            margin-bottom: 5px;
        }}
        .voucher-title {{
            font-size: 16px;
            font-weight: bold;
            margin: 10px 0;
        }}
        .project-info {{
            text-align: center;
            font-size: 14px;
            margin: 10px 0;
        }}
        .approval-info {{
            font-size: 11px;
            margin: 10px 0;
            line-height: 1.4;
        }}
        .location-table {{
            width: 100%;
            border-collapse: collapse;
            margin: 15px 0;
        }}
        .location-table td {{
            border: 1px solid #000;
            padding: 5px;
            font-weight: bold;
        }}
        .main-table {{
            width: 100%;
            border-collapse: collapse;
            margin: 15px 0;
        }}
        .main-table th, .main-table td {{
            border: 1px solid #000;
            padding: 8px;
            text-align: left;
            font-size: 12px;
        }}
        .main-table th {{
            background-color: #f0f0f0;
            font-weight: bold;
        }}
        .signature-section {{
            margin-top: 40px;
            display: flex;
            justify-content: space-between;
        }}
        .signature-box {{
            width: 200px;
            border-top: 1px solid #000;
            text-align: center;
            padding-top: 5px;
        }}
    </style>
</head>
<body>
    {htmlContent}
</body>
</html>";
        }

        private string GenerateIndividualVoucherHtml(VoucherPerson person, Project project, AllowanceType allowanceType, Voucher? voucher = null)
        {
            // Use project-specific settings
            var companyName = voucher?.CompanyName ?? project.CompanyName ?? "National Grid Company (NGC) of Pakistan Limited (Formerly NTDC)";
            var voucherTitle = voucher?.VoucherTitle ?? project.VoucherDescriptionTemplate?.Replace("{ProjectName}", project.Name)
                ?? $"Individual Payment Voucher for Payment to be made on account of Resettlement Allowances under Resettlement Action Plan of {project.Name}";
            var projectInfo = voucher?.ProjectInfo ?? project.Name;

            // Use approval info from project or voucher
            var approvalInfo1 = voucher?.ApprovalInfo1 ?? project.ApprovalInfo1;
            var approvalInfo2 = voucher?.ApprovalInfo2 ?? project.ApprovalInfo2;
            var approvalInfo3 = voucher?.ApprovalInfo3 ?? project.ApprovalInfo3;

            // Use location from affected person or project defaults
            var tehsil = person.Tehsil ?? voucher?.Tehsil ?? project.DefaultTehsil ?? "";
            var district = person.District ?? voucher?.District ?? project.DefaultDistrict ?? "";
            var village = person.Village ?? person.Community?.Name ?? "Unknown";

            // Build approval info HTML only if provided
            var approvalInfoHtml = "";
            if (!string.IsNullOrEmpty(approvalInfo1) || !string.IsNullOrEmpty(approvalInfo2) || !string.IsNullOrEmpty(approvalInfo3))
            {
                approvalInfoHtml = $@"
        <div class='approval-info'>
            {(!string.IsNullOrEmpty(approvalInfo1) ? $"1. {approvalInfo1}<br>" : "")}
            {(!string.IsNullOrEmpty(approvalInfo2) ? $"2. {approvalInfo2}<br>" : "")}
            {(!string.IsNullOrEmpty(approvalInfo3) ? $"3. {approvalInfo3}" : "")}
        </div>";
            }

            // Logo HTML if available
            var logoHtml = !string.IsNullOrEmpty(project.CompanyLogoPath)
                ? $@"<img src=""{project.CompanyLogoPath}"" class=""logo"" alt=""Company Logo"">"
                : "";

            return $@"
    <div class='voucher-container'>
        <div class='header'>
            {logoHtml}
            <div class='header-content'>
                <div class='company-name'>{companyName}</div>
                <div class='voucher-title'>{voucherTitle}</div>
            </div>
        </div>

        <div class='project-info'>
            <strong>{projectInfo}</strong>
        </div>

        {approvalInfoHtml}

        <table class='location-table'>
            <tr>
                <td style='width: 20%'>Village:</td>
                <td style='width: 30%'>{village}</td>
                <td style='width: 20%'>Tehsil:</td>
                <td style='width: 30%'>{tehsil}</td>
            </tr>
            <tr>
                <td>District:</td>
                <td>{district}</td>
                <td>Mauza:</td>
                <td>{person.Mauza ?? "N/A"}</td>
            </tr>
            <tr>
                <td>Patwari Circle:</td>
                <td>{person.PatwariCircle ?? "N/A"}</td>
                <td></td>
                <td></td>
            </tr>
        </table>

        <table class='main-table'>
            <thead>
                <tr>
                    <th>Register Item No.</th>
                    <th>Name of Payee & Father's Name</th>
                    <th>CNIC No.</th>
                    <th>Khasra Number</th>
                    <th>Affected Land/ Structure</th>
                    <th>RAP Allowance Detail</th>
                    <th>Amount (PKR)</th>
                    <th>Cheque No. and Date</th>
                    <th>Signature of Payee</th>
                    <th>Thumb Impression</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>{person.RegisterNo ?? person.ItemNo ?? ""}</td>
                    <td>{person.FullName} S/O {person.FatherName ?? ""}</td>
                    <td>{person.GovernmentId ?? ""}</td>
                    <td>{person.KhasraNo}</td>
                    <td>{person.PropertyType ?? "Land"}</td>
                    <td>{allowanceType?.Name ?? "Allowance"}</td>
                    <td>{person.Amount:N0}/-</td>
                    <td>{person.ChequeNumber} {person.ChequeDate?.ToString("dd/MM/yyyy")}</td>
                    <td></td>
                    <td></td>
                </tr>
            </tbody>
        </table>

        <div class='signature-section'>
            <div class='signature-box'>Signature of Payee</div>
            <div class='signature-box'>Thumb Impression</div>
        </div>
    </div>";
        }

        private async Task LoadViewData()
        {
            ViewBag.Projects = await _context.Projects.OrderBy(p => p.Name).ToListAsync();
            ViewBag.AllowanceTypes = await _context.AllowanceTypes.OrderBy(at => at.Name).ToListAsync();
        }
    }
}