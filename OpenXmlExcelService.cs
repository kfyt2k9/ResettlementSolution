using ClosedXML.Excel;
using ResettlementSolution.Models;
using System.Data;

namespace ResettlementSolution.Services
{
    public class OpenXmlExcelService : IExcelService
    {
        private readonly ILogger<OpenXmlExcelService> _logger;

        public OpenXmlExcelService(ILogger<OpenXmlExcelService> logger)
        {
            _logger = logger;
        }

        public Task<byte[]> GenerateExcelReportAsync<T>(IEnumerable<T> data, string worksheetName = "Report")
        {
            try
            {
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add(worksheetName);

                // Add headers
                var properties = typeof(T).GetProperties();
                for (int i = 0; i < properties.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = properties[i].Name;
                }

                // Add data
                int row = 2;
                foreach (var item in data)
                {
                    for (int col = 0; col < properties.Length; col++)
                    {
                        var value = properties[col].GetValue(item);
                        worksheet.Cell(row, col + 1).Value = value?.ToString() ?? string.Empty;
                    }
                    row++;
                }

                // Format headers
                var headerRange = worksheet.Range(1, 1, 1, properties.Length);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return Task.FromResult(stream.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating Excel report");
                throw;
            }
        }

        public Task<byte[]> GenerateExcelFromDataTableAsync(DataTable dataTable, string worksheetName = "Data")
        {
            try
            {
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add(worksheetName);

                // Add headers
                for (int i = 0; i < dataTable.Columns.Count; i++)
                {
                    worksheet.Cell(1, i + 1).Value = dataTable.Columns[i].ColumnName;
                }

                // Add data
                for (int row = 0; row < dataTable.Rows.Count; row++)
                {
                    for (int col = 0; col < dataTable.Columns.Count; col++)
                    {
                        worksheet.Cell(row + 2, col + 1).Value = dataTable.Rows[row][col]?.ToString() ?? string.Empty;
                    }
                }

                // Format headers
                var headerRange = worksheet.Range(1, 1, 1, dataTable.Columns.Count);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return Task.FromResult(stream.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating Excel from DataTable");
                throw;
            }
        }

        public Task<MemoryStream> GenerateAffectedPeopleReportAsync(IEnumerable<AffectedPerson> people)
        {
            try
            {
                var memoryStream = new MemoryStream();
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Affected People");

                // Define headers
                var headers = new[]
                {
                    "Full Name", "Father Name", "CNIC", "Gender", "Date of Birth", "Age",
                    "Contact Phone", "Address", "Land Area", "Khasra No", "Property Type",
                    "Land Location", "Community", "Project", "Status", "Total Allowances",
                    "Paid Amount", "Pending Amount"
                };

                // Add headers
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }

                // Add data
                int row = 2;
                foreach (var person in people)
                {
                    worksheet.Cell(row, 1).Value = person.FullName;
                    worksheet.Cell(row, 2).Value = person.FatherName ?? "N/A";
                    worksheet.Cell(row, 3).Value = person.GovernmentId ?? "N/A";
                    worksheet.Cell(row, 4).Value = person.Gender ?? "N/A";
                    worksheet.Cell(row, 5).Value = person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "N/A";
                    worksheet.Cell(row, 6).Value = person.Age ?? "N/A";
                    worksheet.Cell(row, 7).Value = person.ContactPhone ?? "N/A";
                    worksheet.Cell(row, 8).Value = person.Address ?? "N/A";
                    worksheet.Cell(row, 9).Value = person.LandArea?.ToString("F2") ?? "N/A";
                    worksheet.Cell(row, 10).Value = person.KhasraNo;
                    worksheet.Cell(row, 11).Value = person.PropertyType ?? "N/A";
                    worksheet.Cell(row, 12).Value = person.LandLocation ?? "N/A";
                    worksheet.Cell(row, 13).Value = person.Community?.Name ?? "N/A";
                    worksheet.Cell(row, 14).Value = person.Project?.Name ?? "N/A";
                    worksheet.Cell(row, 15).Value = person.Status;
                    worksheet.Cell(row, 16).Value = person.TotalAllowances;
                    worksheet.Cell(row, 17).Value = person.PaidAmount;
                    worksheet.Cell(row, 18).Value = person.PendingAmount;
                    row++;
                }

                // Format headers
                var headerRange = worksheet.Range(1, 1, 1, headers.Length);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

                worksheet.Columns().AdjustToContents();

                workbook.SaveAs(memoryStream);
                memoryStream.Position = 0;
                return Task.FromResult(memoryStream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating affected people report");
                throw;
            }
        }

        public Task<MemoryStream> GenerateAllowancePaymentsReportAsync(IEnumerable<AllowancePayment> payments)
        {
            try
            {
                var memoryStream = new MemoryStream();
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Allowance Payments");

                // Define headers
                var headers = new[]
                {
                    "Person Name", "Father Name", "CNIC", "Allowance Type", "Amount",
                    "Payment Status", "Payment Date", "Cheque Number", "Payment Method",
                    "Remarks", "Project", "Community"
                };

                // Add headers
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }

                // Add data
                int row = 2;
                foreach (var payment in payments)
                {
                    worksheet.Cell(row, 1).Value = payment.Person?.FullName ?? "N/A";
                    worksheet.Cell(row, 2).Value = payment.Person?.FatherName ?? "N/A";
                    worksheet.Cell(row, 3).Value = payment.Person?.GovernmentId ?? "N/A";
                    worksheet.Cell(row, 4).Value = payment.AllowanceType?.Name ?? "N/A";
                    worksheet.Cell(row, 5).Value = payment.Amount;
                    worksheet.Cell(row, 6).Value = payment.PaymentStatus?.Name ?? "N/A";
                    worksheet.Cell(row, 7).Value = payment.PaymentDate?.ToString("yyyy-MM-dd") ?? "N/A";
                    worksheet.Cell(row, 8).Value = payment.ChequeNumber ?? "N/A";
                    worksheet.Cell(row, 9).Value = payment.PaymentMethod ?? "N/A";
                    worksheet.Cell(row, 10).Value = payment.Remarks ?? "N/A";
                    worksheet.Cell(row, 11).Value = payment.Project?.Name ?? "N/A";
                    worksheet.Cell(row, 12).Value = payment.Person?.Community?.Name ?? "N/A";
                    row++;
                }

                // Format headers
                var headerRange = worksheet.Range(1, 1, 1, headers.Length);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGreen;

                worksheet.Columns().AdjustToContents();

                workbook.SaveAs(memoryStream);
                memoryStream.Position = 0;
                return Task.FromResult(memoryStream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating allowance payments report");
                throw;
            }
        }

        public Task<MemoryStream> GenerateComprehensiveReportAsync(ReportData reportData)
        {
            try
            {
                var memoryStream = new MemoryStream();
                using var workbook = new XLWorkbook();

                // Summary Sheet
                var summarySheet = workbook.Worksheets.Add("Summary");
                GenerateSummarySheet(summarySheet, reportData);

                // Community Breakdown Sheet
                var communitySheet = workbook.Worksheets.Add("Community Breakdown");
                GenerateCommunitySheet(communitySheet, reportData);

                // Detailed Data Sheet
                var detailsSheet = workbook.Worksheets.Add("Affected People");
                GenerateDetailsSheet(detailsSheet, reportData);

                workbook.SaveAs(memoryStream);
                memoryStream.Position = 0;
                return Task.FromResult(memoryStream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating comprehensive report");
                throw;
            }
        }

        private void GenerateSummarySheet(IXLWorksheet worksheet, ReportData reportData)
        {
            worksheet.Cell(1, 1).Value = "Comprehensive Affected People Report";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;

            worksheet.Cell(3, 1).Value = "Generated On:";
            worksheet.Cell(3, 2).Value = DateTime.Now.ToString("MMMM dd, yyyy 'at' hh:mm tt");

            // Statistics
            worksheet.Cell(5, 1).Value = "Summary Statistics";
            worksheet.Cell(5, 1).Style.Font.Bold = true;
            worksheet.Cell(5, 1).Style.Font.FontSize = 14;

            var stats = reportData.Statistics;
            worksheet.Cell(6, 1).Value = "Total People:";
            worksheet.Cell(6, 2).Value = stats.TotalPeople;

            worksheet.Cell(7, 1).Value = "Total Communities:";
            worksheet.Cell(7, 2).Value = stats.TotalCommunities;

            worksheet.Cell(8, 1).Value = "Total Allowances:";
            worksheet.Cell(8, 2).Value = stats.TotalAllowanceAmount;
            worksheet.Cell(8, 2).Style.NumberFormat.Format = "#,##0.00";

            worksheet.Cell(9, 1).Value = "Paid Amount:";
            worksheet.Cell(9, 2).Value = stats.PaidAmount;
            worksheet.Cell(9, 2).Style.NumberFormat.Format = "#,##0.00";

            worksheet.Cell(10, 1).Value = "Average Land Area:";
            worksheet.Cell(10, 2).Value = stats.AverageLandArea;
            worksheet.Cell(10, 2).Style.NumberFormat.Format = "0.00";

            worksheet.Columns().AdjustToContents();
        }

        private void GenerateCommunitySheet(IXLWorksheet worksheet, ReportData reportData)
        {
            // Headers
            var headers = new[] { "Community", "People Count", "Total Allowances", "Average Land Area" };
            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
            }

            // Data
            int row = 2;
            foreach (var community in reportData.CommunityBreakdown)
            {
                worksheet.Cell(row, 1).Value = community.CommunityName;
                worksheet.Cell(row, 2).Value = community.PeopleCount;
                worksheet.Cell(row, 3).Value = community.TotalAllowances;
                worksheet.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 4).Value = community.AverageLandArea;
                worksheet.Cell(row, 4).Style.NumberFormat.Format = "0.00";
                row++;
            }

            worksheet.Columns().AdjustToContents();
        }

        private void GenerateDetailsSheet(IXLWorksheet worksheet, ReportData reportData)
        {
            // Headers
            var headers = new[]
            {
                "Full Name", "Father Name", "CNIC", "Gender", "Date of Birth", "Age",
                "Contact Phone", "Address", "Land Area", "Khasra No", "Property Type",
                "Land Location", "Community", "Project", "Status", "Total Allowances",
                "Paid Amount", "Pending Amount"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
            }

            // Data
            int row = 2;
            foreach (var person in reportData.AffectedPeople)
            {
                worksheet.Cell(row, 1).Value = person.FullName;
                worksheet.Cell(row, 2).Value = person.FatherName ?? "N/A";
                worksheet.Cell(row, 3).Value = person.GovernmentId ?? "N/A";
                worksheet.Cell(row, 4).Value = person.Gender ?? "N/A";
                worksheet.Cell(row, 5).Value = person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "N/A";
                worksheet.Cell(row, 6).Value = person.Age ?? "N/A";
                worksheet.Cell(row, 7).Value = person.ContactPhone ?? "N/A";
                worksheet.Cell(row, 8).Value = person.Address ?? "N/A";
                worksheet.Cell(row, 9).Value = person.LandArea ?? 0;
                worksheet.Cell(row, 9).Style.NumberFormat.Format = "0.00";
                worksheet.Cell(row, 10).Value = person.KhasraNo;
                worksheet.Cell(row, 11).Value = person.PropertyType ?? "N/A";
                worksheet.Cell(row, 12).Value = person.LandLocation ?? "N/A";
                worksheet.Cell(row, 13).Value = person.Community?.Name ?? "N/A";
                worksheet.Cell(row, 14).Value = person.Project?.Name ?? "N/A";
                worksheet.Cell(row, 15).Value = person.Status;
                worksheet.Cell(row, 16).Value = person.TotalAllowances;
                worksheet.Cell(row, 16).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 17).Value = person.PaidAmount;
                worksheet.Cell(row, 17).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 18).Value = person.PendingAmount;
                worksheet.Cell(row, 18).Style.NumberFormat.Format = "#,##0.00";
                row++;
            }

            worksheet.Columns().AdjustToContents();
        }
    }
}