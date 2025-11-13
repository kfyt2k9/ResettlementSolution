using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using ResettlementSolution.Services;
using System.Text;

namespace ResettlementSolution.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ResettlementDbContext _context;
        private readonly IExcelService _excelService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(ResettlementDbContext context, IExcelService excelService, ILogger<ReportsController> logger)
        {
            _context = context;
            _excelService = excelService;
            _logger = logger;
        }

        // GET: Reports
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> Index()
        {
            await LoadViewData();
            return View();
        }

        // POST: Reports/GenerateReport
        [HttpPost]
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> GenerateReport(ReportFilter filter)
        {
            try
            {
                var reportData = await GenerateReportData(filter);

                switch (filter.ReportType?.ToLower())
                {
                    case "excel":
                        return await ExportToExcel(reportData, filter);
                    case "pdf":
                        return ExportToPdf(reportData, filter);
                    case "preview":
                    default:
                        await LoadViewData();
                        return View("ReportPreview", reportData);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error generating report: {ex.Message}";
                await LoadViewData();
                return View("Index");
            }
        }

        // GET: Reports/QuickProjectReport
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> QuickProjectReport(int projectId)
        {
            var filter = new ReportFilter
            {
                ProjectId = projectId,
                ReportType = "preview"
            };

            var reportData = await GenerateReportData(filter);
            return View("ReportPreview", reportData);
        }

        // GET: Reports/QuickCommunityReport
        [Authorize(Policy = "ViewerOrAdmin")]
        public async Task<IActionResult> QuickCommunityReport(int communityId)
        {
            var filter = new ReportFilter
            {
                CommunityId = communityId,
                ReportType = "preview"
            };

            var reportData = await GenerateReportData(filter);
            return View("ReportPreview", reportData);
        }

        private async Task<ReportData> GenerateReportData(ReportFilter filter)
        {
            var query = _context.AffectedPeople
                .Include(p => p.Community)
                .Include(p => p.Project)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.PaymentStatus)
                .Include(p => p.AllowancePayments!)
                    .ThenInclude(ap => ap.AllowanceType)
                .AsQueryable();

            // Apply filters
            if (filter.ProjectId.HasValue)
            {
                query = query.Where(p => p.ProjectId == filter.ProjectId.Value);
            }

            if (filter.CommunityId.HasValue)
            {
                query = query.Where(p => p.CommunityId == filter.CommunityId.Value);
            }

            if (!string.IsNullOrEmpty(filter.PropertyType))
            {
                query = query.Where(p => p.PropertyType == filter.PropertyType);
            }

            if (filter.HasAllowances.HasValue)
            {
                if (filter.HasAllowances.Value)
                {
                    query = query.Where(p => p.AllowancePayments!.Any());
                }
                else
                {
                    query = query.Where(p => !p.AllowancePayments!.Any());
                }
            }

            var affectedPeople = await query.OrderBy(p => p.FullName).ToListAsync();

            // Calculate statistics
            var peopleWithLandArea = affectedPeople.Where(p => p.LandArea.HasValue).ToList();
            var averageLandArea = peopleWithLandArea.Any() ? peopleWithLandArea.Average(p => p.LandArea!.Value) : 0;

            var statistics = new ReportStatistics
            {
                TotalPeople = affectedPeople.Count,
                TotalCommunities = affectedPeople.Select(p => p.CommunityId).Distinct().Count(),
                TotalAllowanceAmount = affectedPeople.Sum(p => p.TotalAllowances),
                PaidAmount = affectedPeople.Sum(p => p.PaidAmount),
                AverageLandArea = averageLandArea
            };

            // Calculate community breakdown
            var communityBreakdown = affectedPeople
                .GroupBy(p => new { p.CommunityId, CommunityName = p.Community != null ? p.Community.Name : "Unknown" })
                .Select(g => new CommunityBreakdown
                {
                    CommunityName = g.Key.CommunityName,
                    PeopleCount = g.Count(),
                    TotalAllowances = g.Sum(p => p.TotalAllowances),
                    AverageLandArea = g.Where(p => p.LandArea.HasValue).Average(p => p.LandArea ?? 0)
                })
                .ToList();

            return new ReportData
            {
                AffectedPeople = affectedPeople,
                Statistics = statistics,
                CommunityBreakdown = communityBreakdown
            };
        }

        private async Task<IActionResult> ExportToExcel(ReportData reportData, ReportFilter filter)
        {
            try
            {
                var stream = await _excelService.GenerateComprehensiveReportAsync(reportData);
                var fileName = $"Comprehensive_Report_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                // Fallback to CSV if Excel generation fails
                _logger.LogError(ex, "Error generating Excel report, falling back to CSV");
                return ExportToCsv(reportData, filter);
            }
        }

        private IActionResult ExportToCsv(ReportData reportData, ReportFilter filter)
        {
            var csv = new StringBuilder();

            // Header
            csv.AppendLine("FullName,FatherName,CNIC,Gender,DateOfBirth,Age,IsDeceased,DateOfDeath,ContactPhone,Address,LandArea,KhasraNo,PropertyType,LandLocation,Community,Project,TotalAllowances,PaidAmount,PendingAmount,PaymentCount,Status");

            // Data
            foreach (var person in reportData.AffectedPeople)
            {
                csv.AppendLine($"\"{person.FullName}\",\"{person.FatherName ?? "N/A"}\",\"{person.GovernmentId ?? "N/A"}\",\"{person.Gender ?? "N/A"}\",\"{person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "N/A"}\",\"{person.Age ?? "N/A"}\",\"{person.IsDeceased}\",\"{person.DateOfDeath?.ToString("yyyy-MM-dd") ?? "N/A"}\",\"{person.ContactPhone ?? "N/A"}\",\"{person.Address ?? "N/A"}\",\"{person.LandArea?.ToString("F2") ?? "N/A"}\",\"{person.KhasraNo}\",\"{person.PropertyType ?? "N/A"}\",\"{person.LandLocation ?? "N/A"}\",\"{person.Community?.Name ?? "N/A"}\",\"{person.Project?.Name ?? "N/A"}\",\"{person.TotalAllowances}\",\"{person.PaidAmount}\",\"{person.PendingAmount}\",\"{person.GetAllowancePaymentCount()}\",\"{person.Status}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"AffectedPeople_Report_{DateTime.Now:yyyyMMddHHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }

        private IActionResult ExportToPdf(ReportData reportData, ReportFilter filter)
        {
            // For now, return HTML that can be printed as PDF
            // You can implement proper PDF generation using QuestPDF or other libraries
            var htmlContent = GeneratePdfHtml(reportData);
            var bytes = Encoding.UTF8.GetBytes(htmlContent);

            return File(bytes, "text/html", $"AffectedPeople_Report_{DateTime.Now:yyyyMMddHHmmss}.html");
        }

        private string GeneratePdfHtml(ReportData reportData)
        {
            var sb = new StringBuilder();

            sb.AppendLine($@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; margin: 20px; }}
                        .header {{ text-align: center; margin-bottom: 30px; border-bottom: 2px solid #333; padding-bottom: 20px; }}
                        .statistics {{ background: #f8f9fa; padding: 20px; margin-bottom: 20px; border-radius: 5px; }}
                        .stat-grid {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 15px; }}
                        .stat-item {{ text-align: center; }}
                        .stat-value {{ font-size: 24px; font-weight: bold; margin-bottom: 5px; }}
                        .stat-label {{ font-size: 14px; color: #666; }}
                        table {{ width: 100%; border-collapse: collapse; margin-bottom: 20px; }}
                        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
                        th {{ background-color: #f2f2f2; font-weight: bold; }}
                        .community-table {{ margin-bottom: 30px; }}
                        .footer {{ text-align: center; margin-top: 30px; padding-top: 20px; border-top: 1px solid #ddd; color: #666; }}
                    </style>
                </head>
                <body>
                    <div class='header'>
                        <h1>Comprehensive Affected People Report</h1>
                        <p>Generated on: {DateTime.Now:MMMM dd, yyyy 'at' hh:mm tt}</p>
                    </div>

                    <div class='statistics'>
                        <h2>Summary Statistics</h2>
                        <div class='stat-grid'>
                            <div class='stat-item'>
                                <div class='stat-value'>{reportData.Statistics.TotalPeople}</div>
                                <div class='stat-label'>Total People</div>
                            </div>
                            <div class='stat-item'>
                                <div class='stat-value'>{reportData.Statistics.TotalCommunities}</div>
                                <div class='stat-label'>Communities</div>
                            </div>
                            <div class='stat-item'>
                                <div class='stat-value'>{reportData.Statistics.TotalAllowanceAmount.ToString("C")}</div>
                                <div class='stat-label'>Total Allowances</div>
                            </div>
                            <div class='stat-item'>
                                <div class='stat-value'>{reportData.Statistics.PaidAmount.ToString("C")}</div>
                                <div class='stat-label'>Paid Amount</div>
                            </div>
                        </div>
                    </div>");

            // Community Breakdown
            if (reportData.CommunityBreakdown.Any())
            {
                sb.AppendLine(@"
                    <div class='community-table'>
                        <h2>Community Breakdown</h2>
                        <table>
                            <thead>
                                <tr>
                                    <th>Community</th>
                                    <th>People</th>
                                    <th>Total Allowances</th>
                                    <th>Avg Land Area</th>
                                </tr>
                            </thead>
                            <tbody>");

                foreach (var community in reportData.CommunityBreakdown)
                {
                    sb.AppendLine($@"
                                <tr>
                                    <td>{community.CommunityName}</td>
                                    <td>{community.PeopleCount}</td>
                                    <td>{community.TotalAllowances.ToString("C")}</td>
                                    <td>{community.AverageLandArea.ToString("F2")} Acres</td>
                                </tr>");
                }

                sb.AppendLine(@"
                            </tbody>
                        </table>
                    </div>");
            }

            // Detailed People List
            sb.AppendLine(@"
                    <div>
                        <h2>Detailed People List</h2>
                        <table>
                            <thead>
                                <tr>
                                    <th>Name</th>
                                    <th>Father Name</th>
                                    <th>CNIC</th>
                                    <th>Community</th>
                                    <th>Land Area</th>
                                    <th>Allowances</th>
                                    <th>Status</th>
                                </tr>
                            </thead>
                            <tbody>");

            foreach (var person in reportData.AffectedPeople)
            {
                string status, statusColor;
                if (person.PaidAmount == person.TotalAllowances && person.TotalAllowances > 0)
                {
                    status = "Fully Paid";
                    statusColor = "color: green;";
                }
                else if (person.PaidAmount > 0)
                {
                    status = "Partially Paid";
                    statusColor = "color: orange;";
                }
                else
                {
                    status = "Pending";
                    statusColor = "color: red;";
                }

                sb.AppendLine($@"
                                <tr>
                                    <td>{person.FullName}</td>
                                    <td>{person.FatherName ?? "N/A"}</td>
                                    <td>{person.GovernmentId ?? "N/A"}</td>
                                    <td>{person.Community?.Name ?? "N/A"}</td>
                                    <td>{person.LandArea?.ToString("F2") ?? "N/A"} Acres</td>
                                    <td>{person.TotalAllowances.ToString("C")}</td>
                                    <td style='{statusColor}'>{status}</td>
                                </tr>");
            }

            sb.AppendLine(@"
                            </tbody>
                        </table>
                    </div>

                    <div class='footer'>
                        <p>Report generated by Resettlement Solution System</p>
                        <p>Page generated on: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + @"</p>
                    </div>
                </body>
                </html>");

            return sb.ToString();
        }

        private async Task LoadViewData()
        {
            ViewBag.Projects = await _context.Projects.OrderBy(p => p.Name).ToListAsync();
            ViewBag.Communities = await _context.Communities.Include(c => c.Project).OrderBy(c => c.Name).ToListAsync();
            ViewBag.PropertyTypes = new[] { "Residential", "Agricultural", "Commercial", "Industrial" };
        }
    }
}