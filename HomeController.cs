using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    public class HomeController : Controller
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ResettlementDbContext db, ILogger<HomeController> logger)
        {
            _db = db;
            _logger = logger;
        }

        public IActionResult Index() => View();
        public IActionResult Privacy() => View();
        public IActionResult Help() => View();

        [HttpGet]
        public IActionResult Contact()
        {
            return View(new ContactMessage());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactMessage model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Save to database only (remove email functionality for now)
                model.SubmittedAt = DateTime.UtcNow;
                model.Status = "New";
                model.Priority = DeterminePriority(model.Subject, model.Message);

                _db.ContactMessages.Add(model);
                await _db.SaveChangesAsync();

                _logger.LogInformation("New contact message saved from {Email}", model.Email);

                TempData["SuccessMessage"] = "🎉 Thank you for your message! We'll get back to you within 24 hours.";
                return RedirectToAction("Contact");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing contact message from {Email}", model.Email);
                TempData["ErrorMessage"] = "😔 Sorry, there was an error sending your message. Please try again or contact us directly.";
                return View(model);
            }
        }

        private string DeterminePriority(string subject, string message)
        {
            if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(message))
                return "Normal";

            var urgentKeywords = new[] { "urgent", "emergency", "critical", "asap", "immediately", "broken", "not working", "error" };
            var lowKeywords = new[] { "information", "general", "curious", "question" };

            var text = (subject + " " + message).ToLower();

            if (urgentKeywords.Any(keyword => text.Contains(keyword)))
                return "Urgent";
            if (lowKeywords.Any(keyword => text.Contains(keyword)))
                return "Low";

            return "Normal";
        }
    }
}