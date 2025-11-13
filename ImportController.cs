using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;

namespace ResettlementSolution.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ImportController : Controller
    {
        private readonly IExcelImportService _importService;
        private readonly ResettlementDbContext _db;
        private readonly ILogger<ImportController> _logger;

        public ImportController(IExcelImportService importService, ResettlementDbContext db, ILogger<ImportController> logger)
        {
            _importService = importService;
            _db = db;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var projects = _db.Projects.OrderBy(p => p.Name).ToList();
            return View(projects);
        }

        [HttpPost]
        public async Task<IActionResult> UploadAffectedPeople(IFormFile file, string projectCode, string fileType = "excel")
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = file.OpenReadStream();
                ImportResult result;

                if (fileType == "csv" || file.FileName.EndsWith(".csv"))
                {
                    result = await _importService.ImportAffectedPeopleFromCsvAsync(stream, projectCode);
                }
                else
                {
                    result = await _importService.ImportAffectedPeopleAsync(stream, projectCode);
                }

                ProcessImportResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing affected people");
                TempData["Error"] = $"Import failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UploadAllowancePayments(IFormFile file, string fileType = "excel")
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var stream = file.OpenReadStream();
                ImportResult result;

                if (fileType == "csv" || file.FileName.EndsWith(".csv"))
                {
                    result = await _importService.ImportAllowancePaymentsFromCsvAsync(stream);
                }
                else
                {
                    result = await _importService.ImportAllowancePaymentsAsync(stream);
                }

                ProcessImportResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing allowance payments");
                TempData["Error"] = $"Import failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> DownloadTemplate(string type, string format = "excel")
        {
            try
            {
                if (string.IsNullOrEmpty(type) || (type != "affected-people" && type != "allowance-payments"))
                {
                    TempData["Error"] = "Invalid template type specified.";
                    return RedirectToAction(nameof(Index));
                }

                MemoryStream stream;
                string fileName;
                string contentType;

                if (format == "csv")
                {
                    stream = await _importService.GenerateCsvTemplateAsync(type);
                    fileName = type == "affected-people"
                        ? $"Affected-People-Template-{DateTime.Now:yyyyMMdd}.csv"
                        : $"Allowance-Payments-Template-{DateTime.Now:yyyyMMdd}.csv";
                    contentType = "text/csv";
                }
                else
                {
                    stream = await _importService.GenerateTemplateAsync(type);
                    fileName = type == "affected-people"
                        ? $"Affected-People-Template-{DateTime.Now:yyyyMMdd}.xlsx"
                        : $"Allowance-Payments-Template-{DateTime.Now:yyyyMMdd}.xlsx";
                    contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                }

                if (stream == null || stream.Length == 0)
                {
                    TempData["Error"] = "Failed to generate template file.";
                    return RedirectToAction(nameof(Index));
                }

                stream.Position = 0;
                return File(stream, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading template: {TemplateType}", type);
                TempData["Error"] = $"Error downloading template: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        private void ProcessImportResult(ImportResult result)
        {
            if (result.Failed > 0)
            {
                TempData["Warning"] = $"{result.Successful} records imported successfully, {result.Failed} failed.";
                if (result.Errors.Any())
                {
                    TempData["ImportErrors"] = result.Errors.Take(10).ToList();
                }
            }
            else
            {
                TempData["Success"] = $"{result.Successful} records imported successfully!";
            }

            if (result.Warnings.Any())
            {
                TempData["ImportWarnings"] = result.Warnings.Take(10).ToList();
            }
        }
    }
}