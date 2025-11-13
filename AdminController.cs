using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;

namespace ResettlementSolution.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ResettlementDbContext db, ILogger<AdminController> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IActionResult> ContactMessages(string status = "all", string priority = "all")
        {
            var query = _db.ContactMessages.AsQueryable();

            if (status != "all")
                query = query.Where(m => m.Status == status);

            if (priority != "all")
                query = query.Where(m => m.Priority == priority);

            var messages = await query.OrderByDescending(m => m.SubmittedAt).ToListAsync();

            ViewBag.StatusFilter = status;
            ViewBag.PriorityFilter = priority;
            ViewBag.TotalCount = await _db.ContactMessages.CountAsync();
            ViewBag.NewCount = await _db.ContactMessages.CountAsync(m => m.Status == "New");
            ViewBag.UrgentCount = await _db.ContactMessages.CountAsync(m => m.Priority == "Urgent");

            return View(messages);
        }

        public async Task<IActionResult> MessageDetails(int id)
        {
            var message = await _db.ContactMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            // Mark as read
            if (!message.IsRead)
            {
                message.IsRead = true;
                message.ReadAt = DateTime.UtcNow;
                message.Status = "Read";
                await _db.SaveChangesAsync();
            }

            return View(message);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status, string adminNotes)
        {
            var message = await _db.ContactMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            message.Status = status;
            message.AdminNotes = adminNotes;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Message status updated to {status}";
            return RedirectToAction("MessageDetails", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> SendResponse(int id, string response)
        {
            var message = await _db.ContactMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            message.Response = response;
            message.RespondedAt = DateTime.UtcNow;
            message.Status = "Replied";
            await _db.SaveChangesAsync();

            // Here you would send the response email
            // await _emailService.SendAdminResponseAsync(message, response);

            TempData["SuccessMessage"] = "Response sent successfully!";
            return RedirectToAction("MessageDetails", new { id });
        }

        public async Task<IActionResult> DeleteMessage(int id)
        {
            var message = await _db.ContactMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            _db.ContactMessages.Remove(message);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Message deleted successfully";
            return RedirectToAction("ContactMessages");
        }
    }
}