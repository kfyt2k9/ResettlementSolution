using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class AllowancePaymentsController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly IAuditService _audit;

        public AllowancePaymentsController(ResettlementDbContext db, IAuditService audit)
        {
            _db = db;
            _audit = audit;
        }

        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Index(int? projectId, int? personId)
        {
            var query = _db.AllowancePayments
                .Include(ap => ap.Person!)
                    .ThenInclude(p => p.Community)
                .Include(ap => ap.AllowanceType!)
                .Include(ap => ap.PaymentStatus!)
                .Include(ap => ap.Project!)
                .Where(ap => !ap.IsDeleted)
                .AsQueryable();

            if (projectId.HasValue)
            {
                query = query.Where(ap => ap.ProjectId == projectId.Value);
                ViewBag.ProjectId = projectId;
                var project = await _db.Projects.FindAsync(projectId);
                ViewBag.ProjectName = project?.Name;
            }

            if (personId.HasValue)
            {
                query = query.Where(ap => ap.PersonId == personId.Value);
                var person = await _db.AffectedPeople
                    .Include(p => p.Community)
                    .FirstOrDefaultAsync(p => p.PersonId == personId.Value);
                ViewBag.PersonName = person?.FullName;
            }

            var payments = await query.OrderByDescending(ap => ap.CreatedAt).ToListAsync();
            return View(payments);
        }

        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create(int personId)
        {
            var person = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .FirstOrDefaultAsync(p => p.PersonId == personId);

            if (person == null)
            {
                return NotFound();
            }

            var allowanceTypes = await _db.AllowanceTypes
                .Where(at => at.ProjectId == person.ProjectId)
                .ToListAsync();

            var paymentStatuses = await _db.PaymentStatuses.ToListAsync();

            ViewBag.Person = person;
            ViewBag.AllowanceTypes = allowanceTypes;
            ViewBag.PaymentStatuses = paymentStatuses;

            // ✅ FIX: Create and initialize the model
            var model = new AllowancePayment
            {
                PersonId = personId,
                ProjectId = person.ProjectId,
                TotalLandArea = person.LandArea ?? 0
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AllowancePayment payment)
        {
            if (ModelState.IsValid)
            {
                // Get person details for land area
                var person = await _db.AffectedPeople.FindAsync(payment.PersonId);
                if (person != null)
                {
                    payment.TotalLandArea = person.LandArea ?? 0;
                }

                payment.CreatedBy = User.Identity?.Name;
                payment.CreatedAt = DateTime.UtcNow;

                _db.AllowancePayments.Add(payment);
                await _db.SaveChangesAsync();

                await _audit.LogAsync("AllowancePayment", payment.PaymentId.ToString(), "CREATE",
                    new { payment.PersonId, payment.AllowanceTypeId, payment.Amount, payment.PaymentStatusId },
                    User.Identity?.Name);

                TempData["Success"] = "Allowance payment recorded successfully!";
                return RedirectToAction(nameof(Index), new { personId = payment.PersonId });
            }

            // Reload view data if validation fails
            var personReload = await _db.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .FirstOrDefaultAsync(p => p.PersonId == payment.PersonId);

            var allowanceTypes = await _db.AllowanceTypes
                .Where(at => at.ProjectId == payment.ProjectId)
                .ToListAsync();

            var paymentStatuses = await _db.PaymentStatuses.ToListAsync();

            ViewBag.Person = personReload;
            ViewBag.AllowanceTypes = allowanceTypes;
            ViewBag.PaymentStatuses = paymentStatuses;

            return View(payment);
        }

        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Edit(int id)
        {
            var payment = await _db.AllowancePayments
                .Include(ap => ap.Person)
                .Include(ap => ap.AllowanceType)
                .FirstOrDefaultAsync(ap => ap.PaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            var allowanceTypes = await _db.AllowanceTypes
                .Where(at => at.ProjectId == payment.ProjectId)
                .ToListAsync();

            var paymentStatuses = await _db.PaymentStatuses.ToListAsync();

            ViewBag.AllowanceTypes = allowanceTypes;
            ViewBag.PaymentStatuses = paymentStatuses;

            return View(payment);
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AllowancePayment payment)
        {
            if (id != payment.PaymentId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingPayment = await _db.AllowancePayments.FindAsync(id);
                    if (existingPayment == null)
                    {
                        return NotFound();
                    }

                    // Update properties
                    existingPayment.AllowanceTypeId = payment.AllowanceTypeId;
                    existingPayment.Amount = payment.Amount;
                    existingPayment.RatePerAcre = payment.RatePerAcre;
                    existingPayment.PaymentStatusId = payment.PaymentStatusId;
                    existingPayment.Remarks = payment.Remarks;
                    existingPayment.ChequeNumber = payment.ChequeNumber;
                    existingPayment.ChequeDate = payment.ChequeDate;
                    existingPayment.PaymentDate = payment.PaymentDate;
                    existingPayment.ReceivingDate = payment.ReceivingDate;
                    existingPayment.PaymentMethod = payment.PaymentMethod;
                    existingPayment.BankName = payment.BankName;
                    existingPayment.TransactionReference = payment.TransactionReference;

                    _db.AllowancePayments.Update(existingPayment);
                    await _db.SaveChangesAsync();

                    await _audit.LogAsync("AllowancePayment", payment.PaymentId.ToString(), "UPDATE",
                        new { payment.Amount, payment.PaymentStatusId }, User.Identity?.Name);

                    TempData["Success"] = "Allowance payment updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await AllowancePaymentExists(payment.PaymentId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index), new { personId = payment.PersonId });
            }

            var allowanceTypes = await _db.AllowanceTypes
                .Where(at => at.ProjectId == payment.ProjectId)
                .ToListAsync();

            var paymentStatuses = await _db.PaymentStatuses.ToListAsync();

            ViewBag.AllowanceTypes = allowanceTypes;
            ViewBag.PaymentStatuses = paymentStatuses;

            return View(payment);
        }

        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(int id)
        {
            var payment = await _db.AllowancePayments
                .Include(ap => ap.Person)
                .Include(ap => ap.AllowanceType)
                .Include(ap => ap.PaymentStatus)
                .FirstOrDefaultAsync(ap => ap.PaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var payment = await _db.AllowancePayments.FindAsync(id);
            if (payment != null)
            {
                payment.IsDeleted = true;
                await _db.SaveChangesAsync();

                await _audit.LogAsync("AllowancePayment", payment.PaymentId.ToString(), "DELETE",
                    new { payment.PersonId, payment.Amount }, User.Identity?.Name);

                TempData["Success"] = "Allowance payment deleted successfully!";
            }

            return RedirectToAction(nameof(Index), new { personId = payment?.PersonId });
        }

        private async Task<bool> AllowancePaymentExists(int id)
        {
            return await _db.AllowancePayments.AnyAsync(e => e.PaymentId == id);
        }
    }
}