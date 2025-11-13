using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class CustomFieldsController : Controller
    {
        private readonly ResettlementDbContext _context;

        public CustomFieldsController(ResettlementDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.CustomFields.OrderBy(cf => cf.DisplayOrder).ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomField customField)
        {
            if (ModelState.IsValid)
            {
                // Ensure DisplayOrder is valid
                if (customField.DisplayOrder < 0)
                    customField.DisplayOrder = 0;

                customField.CreatedBy = User.Identity?.Name;
                customField.CreatedAt = DateTime.UtcNow;

                _context.Add(customField);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(customField);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var customField = await _context.CustomFields.FindAsync(id);
            if (customField == null) return NotFound();

            return View(customField);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CustomField customField)
        {
            if (id != customField.CustomFieldId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Ensure DisplayOrder is valid
                    if (customField.DisplayOrder < 0)
                        customField.DisplayOrder = 0;

                    _context.Update(customField);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomFieldExists(customField.CustomFieldId))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(customField);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var customField = await _context.CustomFields.FindAsync(id);
            if (customField == null) return NotFound();

            return View(customField);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var customField = await _context.CustomFields.FindAsync(id);
            if (customField != null)
            {
                _context.CustomFields.Remove(customField);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CustomFieldExists(int id)
        {
            return _context.CustomFields.Any(e => e.CustomFieldId == id);
        }
    }
}