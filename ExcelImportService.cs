using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Data;
using ResettlementSolution.Models;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace ResettlementSolution.Services
{
    public class ExcelImportService : IExcelImportService
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<ExcelImportService> _logger;

        public ExcelImportService(ResettlementDbContext db, ILogger<ExcelImportService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<ImportResult> ImportAffectedPeopleAsync(Stream fileStream, string projectCode)
        {
            var result = new ImportResult();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = workbook.Worksheet(1); // First worksheet

                if (worksheet == null)
                {
                    result.Errors.Add("No worksheet found in the Excel file.");
                    return result;
                }

                var project = await _db.Projects.FirstOrDefaultAsync(p => p.Code == projectCode);
                if (project == null)
                {
                    result.Errors.Add($"Project with code '{projectCode}' not found.");
                    return result;
                }

                var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Skip header row
                result.TotalRecords = rows.Count();

                foreach (var row in rows)
                {
                    var rowNumber = row.RowNumber();
                    try
                    {
                        var importRecord = new AffectedPersonImport
                        {
                            FullName = row.Cell(1).GetString().Trim(),
                            FatherName = row.Cell(2).GetString().Trim(),
                            GovernmentId = row.Cell(3).GetString().Trim(),
                            ContactPhone = row.Cell(4).GetString().Trim(),
                            Address = row.Cell(5).GetString().Trim(),
                            LandArea = decimal.TryParse(row.Cell(6).GetString(), out var landArea) ? landArea : null,
                            LandLocation = row.Cell(7).GetString().Trim(),
                            PropertyType = row.Cell(8).GetString().Trim(),
                            CommunityName = row.Cell(9).GetString().Trim(),
                            ProjectCode = projectCode
                        };

                        // Validate the record
                        var validationResults = new List<ValidationResult>();
                        var validationContext = new ValidationContext(importRecord);
                        bool isValid = Validator.TryValidateObject(importRecord, validationContext, validationResults, true);

                        if (!isValid)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: {string.Join(", ", validationResults.Select(v => v.ErrorMessage))}");
                            continue;
                        }

                        // Check if community exists, create if not
                        var community = await _db.Communities
                            .FirstOrDefaultAsync(c => c.Name == importRecord.CommunityName && c.ProjectId == project.ProjectId);

                        if (community == null)
                        {
                            community = new Community
                            {
                                Name = importRecord.CommunityName,
                                ProjectId = project.ProjectId,
                                CreatedBy = "System Import",
                                CreatedAt = DateTime.UtcNow
                            };
                            _db.Communities.Add(community);
                            await _db.SaveChangesAsync();
                        }

                        // Check for duplicate person
                        var existingPerson = await _db.AffectedPeople
                            .FirstOrDefaultAsync(p =>
                                (p.GovernmentId == importRecord.GovernmentId && !string.IsNullOrEmpty(importRecord.GovernmentId)) ||
                                (p.FullName == importRecord.FullName &&
                                 p.FatherName == importRecord.FatherName &&
                                 p.ProjectId == project.ProjectId));

                        if (existingPerson != null)
                        {
                            result.Warnings.Add($"Row {rowNumber}: Person '{importRecord.FullName}' already exists. Skipping.");
                            result.Failed++;
                            continue;
                        }

                        // Create new person
                        var person = new AffectedPerson
                        {
                            FullName = importRecord.FullName,
                            FatherName = importRecord.FatherName,
                            GovernmentId = importRecord.GovernmentId,
                            ContactPhone = importRecord.ContactPhone,
                            Address = importRecord.Address,
                            LandArea = importRecord.LandArea,
                            LandLocation = importRecord.LandLocation,
                            PropertyType = importRecord.PropertyType,
                            KhasraNo = "Imported", // Default value
                            CommunityId = community.CommunityId,
                            ProjectId = project.ProjectId,
                            CreatedBy = "System Import",
                            CreatedAt = DateTime.UtcNow
                        };

                        _db.AffectedPeople.Add(person);
                        result.Successful++;
                    }
                    catch (Exception ex)
                    {
                        result.Failed++;
                        result.Errors.Add($"Row {rowNumber}: Error processing record - {ex.Message}");
                        _logger.LogError(ex, "Error processing affected person import row {Row}", rowNumber);
                    }
                }

                if (result.Successful > 0)
                {
                    await _db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing affected people");
                result.Errors.Add($"Import failed: {ex.Message}");
            }

            return result;
        }

        public async Task<ImportResult> ImportAllowancePaymentsAsync(Stream fileStream)
        {
            var result = new ImportResult();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = workbook.Worksheet(1);

                if (worksheet == null)
                {
                    result.Errors.Add("No worksheet found in the Excel file.");
                    return result;
                }

                var rows = worksheet.RangeUsed().RowsUsed().Skip(1);
                result.TotalRecords = rows.Count();

                foreach (var row in rows)
                {
                    var rowNumber = row.RowNumber();
                    try
                    {
                        var importRecord = new AllowancePaymentImport
                        {
                            PersonGovernmentId = row.Cell(1).GetString().Trim(),
                            AllowanceTypeName = row.Cell(2).GetString().Trim(),
                            Amount = decimal.TryParse(row.Cell(3).GetString(), out var amount) ? amount : 0,
                            PaymentStatus = row.Cell(4).GetString().Trim(),
                            PaymentDate = DateTime.TryParse(row.Cell(5).GetString(), out var paymentDate) ? paymentDate : null,
                            Remarks = row.Cell(6).GetString().Trim()
                        };

                        // Validate the record
                        var validationResults = new List<ValidationResult>();
                        var validationContext = new ValidationContext(importRecord);
                        bool isValid = Validator.TryValidateObject(importRecord, validationContext, validationResults, true);

                        if (!isValid)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: {string.Join(", ", validationResults.Select(v => v.ErrorMessage))}");
                            continue;
                        }

                        // Find person by government ID
                        var person = await _db.AffectedPeople
                            .FirstOrDefaultAsync(p => p.GovernmentId == importRecord.PersonGovernmentId);

                        if (person == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Person with CNIC '{importRecord.PersonGovernmentId}' not found.");
                            continue;
                        }

                        // Find allowance type
                        var allowanceType = await _db.AllowanceTypes
                            .FirstOrDefaultAsync(at => at.Name == importRecord.AllowanceTypeName && at.ProjectId == person.ProjectId);

                        if (allowanceType == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Allowance type '{importRecord.AllowanceTypeName}' not found for project.");
                            continue;
                        }

                        // Find payment status
                        var paymentStatus = await _db.PaymentStatuses
                            .FirstOrDefaultAsync(ps => ps.Name == importRecord.PaymentStatus);

                        if (paymentStatus == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Payment status '{importRecord.PaymentStatus}' not found.");
                            continue;
                        }

                        // Check for duplicate payment
                        var existingPayment = await _db.AllowancePayments
                            .FirstOrDefaultAsync(ap =>
                                ap.PersonId == person.PersonId &&
                                ap.AllowanceTypeId == allowanceType.AllowanceTypeId &&
                                ap.Amount == importRecord.Amount &&
                                ap.PaymentDate == importRecord.PaymentDate);

                        if (existingPayment != null)
                        {
                            result.Warnings.Add($"Row {rowNumber}: Similar payment already exists for person '{person.FullName}'. Skipping.");
                            result.Failed++;
                            continue;
                        }

                        // Create payment
                        var payment = new AllowancePayment
                        {
                            PersonId = person.PersonId,
                            AllowanceTypeId = allowanceType.AllowanceTypeId,
                            ProjectId = person.ProjectId,
                            Amount = importRecord.Amount,
                            PaymentStatusId = paymentStatus.PaymentStatusId,
                            PaymentDate = importRecord.PaymentDate,
                            Remarks = importRecord.Remarks,
                            Currency = "PKR",
                            PaymentMethod = "Bank Transfer",
                            CreatedBy = "System Import",
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        _db.AllowancePayments.Add(payment);
                        result.Successful++;
                    }
                    catch (Exception ex)
                    {
                        result.Failed++;
                        result.Errors.Add($"Row {rowNumber}: Error processing record - {ex.Message}");
                        _logger.LogError(ex, "Error processing allowance payment import row {Row}", rowNumber);
                    }
                }

                if (result.Successful > 0)
                {
                    await _db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing allowance payments");
                result.Errors.Add($"Import failed: {ex.Message}");
            }

            return result;
        }

        public Task<MemoryStream> GenerateTemplateAsync(string templateType)
        {
            try
            {
                // Use a simpler approach to avoid the ClosedXML compatibility issue
                var memoryStream = CreateSimpleExcelTemplate(templateType);
                return Task.FromResult(memoryStream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating template using ClosedXML, falling back to CSV: {TemplateType}", templateType);
                // Fallback to CSV template
                return GenerateCsvTemplateAsync(templateType);
            }
        }

        private MemoryStream CreateSimpleExcelTemplate(string templateType)
        {
            var memoryStream = new MemoryStream();

            try
            {
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Template");

                if (templateType == "affected-people")
                {
                    // Create affected people template
                    worksheet.Cell(1, 1).Value = "Full Name *";
                    worksheet.Cell(1, 2).Value = "Father/Husband Name";
                    worksheet.Cell(1, 3).Value = "CNIC/Passport";
                    worksheet.Cell(1, 4).Value = "Contact Phone";
                    worksheet.Cell(1, 5).Value = "Address";
                    worksheet.Cell(1, 6).Value = "Land Area (Acres)";
                    worksheet.Cell(1, 7).Value = "Land Location";
                    worksheet.Cell(1, 8).Value = "Property Type";
                    worksheet.Cell(1, 9).Value = "Community Name *";

                    // Add sample data
                    worksheet.Cell(2, 1).Value = "Muhammad Ahmed";
                    worksheet.Cell(2, 2).Value = "Abdul Rehman";
                    worksheet.Cell(2, 3).Value = "12345-6789012-3";
                    worksheet.Cell(2, 4).Value = "0300-1234567";
                    worksheet.Cell(2, 5).Value = "Village ABC, Tehsil XYZ";
                    worksheet.Cell(2, 6).Value = "5.25";
                    worksheet.Cell(2, 7).Value = "Near Main Road";
                    worksheet.Cell(2, 8).Value = "Agricultural";
                    worksheet.Cell(2, 9).Value = "Community A";

                    // Simple formatting without complex styles that might cause issues
                    var headerRange = worksheet.Range(1, 1, 1, 9);
                    headerRange.Style.Font.Bold = true;

                    worksheet.Columns().AdjustToContents();
                }
                else if (templateType == "allowance-payments")
                {
                    // Create allowance payments template
                    worksheet.Cell(1, 1).Value = "Person CNIC *";
                    worksheet.Cell(1, 2).Value = "Allowance Type Name *";
                    worksheet.Cell(1, 3).Value = "Amount *";
                    worksheet.Cell(1, 4).Value = "Payment Status";
                    worksheet.Cell(1, 5).Value = "Payment Date";
                    worksheet.Cell(1, 6).Value = "Remarks";

                    // Add sample data
                    worksheet.Cell(2, 1).Value = "12345-6789012-3";
                    worksheet.Cell(2, 2).Value = "Resettlement Allowance";
                    worksheet.Cell(2, 3).Value = "50000";
                    worksheet.Cell(2, 4).Value = "Paid";
                    worksheet.Cell(2, 5).Value = DateTime.Today.ToString("yyyy-MM-dd");
                    worksheet.Cell(2, 6).Value = "First installment";

                    // Simple formatting
                    var headerRange = worksheet.Range(1, 1, 1, 6);
                    headerRange.Style.Font.Bold = true;

                    worksheet.Columns().AdjustToContents();
                }

                workbook.SaveAs(memoryStream);
                memoryStream.Position = 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateSimpleExcelTemplate for {TemplateType}", templateType);
                throw;
            }

            return memoryStream;
        }

        // CSV Import Methods
        public async Task<ImportResult> ImportAffectedPeopleFromCsvAsync(Stream fileStream, string projectCode)
        {
            var result = new ImportResult();

            try
            {
                using var reader = new StreamReader(fileStream);
                using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

                var records = csv.GetRecords<AffectedPersonImport>().ToList();
                result.TotalRecords = records.Count;

                var project = await _db.Projects.FirstOrDefaultAsync(p => p.Code == projectCode);
                if (project == null)
                {
                    result.Errors.Add($"Project with code '{projectCode}' not found.");
                    return result;
                }

                for (int i = 0; i < records.Count; i++)
                {
                    var record = records[i];
                    var rowNumber = i + 2; // +2 because of header row and 0-based index

                    try
                    {
                        // Validation and processing logic (same as Excel version)
                        var validationResults = new List<ValidationResult>();
                        var validationContext = new ValidationContext(record);
                        bool isValid = Validator.TryValidateObject(record, validationContext, validationResults, true);

                        if (!isValid)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: {string.Join(", ", validationResults.Select(v => v.ErrorMessage))}");
                            continue;
                        }

                        // Check if community exists, create if not
                        var community = await _db.Communities
                            .FirstOrDefaultAsync(c => c.Name == record.CommunityName && c.ProjectId == project.ProjectId);

                        if (community == null)
                        {
                            community = new Community
                            {
                                Name = record.CommunityName,
                                ProjectId = project.ProjectId,
                                CreatedBy = "System Import",
                                CreatedAt = DateTime.UtcNow
                            };
                            _db.Communities.Add(community);
                            await _db.SaveChangesAsync();
                        }

                        // Check for duplicate person
                        var existingPerson = await _db.AffectedPeople
                            .FirstOrDefaultAsync(p =>
                                (p.GovernmentId == record.GovernmentId && !string.IsNullOrEmpty(record.GovernmentId)) ||
                                (p.FullName == record.FullName &&
                                 p.FatherName == record.FatherName &&
                                 p.ProjectId == project.ProjectId));

                        if (existingPerson != null)
                        {
                            result.Warnings.Add($"Row {rowNumber}: Person '{record.FullName}' already exists. Skipping.");
                            result.Failed++;
                            continue;
                        }

                        // Create new person
                        var person = new AffectedPerson
                        {
                            FullName = record.FullName,
                            FatherName = record.FatherName,
                            GovernmentId = record.GovernmentId,
                            ContactPhone = record.ContactPhone,
                            Address = record.Address,
                            LandArea = record.LandArea,
                            LandLocation = record.LandLocation,
                            PropertyType = record.PropertyType,
                            KhasraNo = "Imported",
                            CommunityId = community.CommunityId,
                            ProjectId = project.ProjectId,
                            CreatedBy = "System Import",
                            CreatedAt = DateTime.UtcNow
                        };

                        _db.AffectedPeople.Add(person);
                        result.Successful++;
                    }
                    catch (Exception ex)
                    {
                        result.Failed++;
                        result.Errors.Add($"Row {rowNumber}: Error processing record - {ex.Message}");
                        _logger.LogError(ex, "Error processing affected person CSV import row {Row}", rowNumber);
                    }
                }

                if (result.Successful > 0)
                {
                    await _db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing affected people from CSV");
                result.Errors.Add($"CSV import failed: {ex.Message}");
            }

            return result;
        }

        public async Task<ImportResult> ImportAllowancePaymentsFromCsvAsync(Stream fileStream)
        {
            var result = new ImportResult();

            try
            {
                using var reader = new StreamReader(fileStream);
                using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

                var records = csv.GetRecords<AllowancePaymentImport>().ToList();
                result.TotalRecords = records.Count;

                for (int i = 0; i < records.Count; i++)
                {
                    var record = records[i];
                    var rowNumber = i + 2;

                    try
                    {
                        // Validation and processing logic (same as Excel version)
                        var validationResults = new List<ValidationResult>();
                        var validationContext = new ValidationContext(record);
                        bool isValid = Validator.TryValidateObject(record, validationContext, validationResults, true);

                        if (!isValid)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: {string.Join(", ", validationResults.Select(v => v.ErrorMessage))}");
                            continue;
                        }

                        // Find person by government ID
                        var person = await _db.AffectedPeople
                            .FirstOrDefaultAsync(p => p.GovernmentId == record.PersonGovernmentId);

                        if (person == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Person with CNIC '{record.PersonGovernmentId}' not found.");
                            continue;
                        }

                        // Find allowance type
                        var allowanceType = await _db.AllowanceTypes
                            .FirstOrDefaultAsync(at => at.Name == record.AllowanceTypeName && at.ProjectId == person.ProjectId);

                        if (allowanceType == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Allowance type '{record.AllowanceTypeName}' not found for project.");
                            continue;
                        }

                        // Find payment status
                        var paymentStatus = await _db.PaymentStatuses
                            .FirstOrDefaultAsync(ps => ps.Name == record.PaymentStatus);

                        if (paymentStatus == null)
                        {
                            result.Failed++;
                            result.Errors.Add($"Row {rowNumber}: Payment status '{record.PaymentStatus}' not found.");
                            continue;
                        }

                        // Check for duplicate payment
                        var existingPayment = await _db.AllowancePayments
                            .FirstOrDefaultAsync(ap =>
                                ap.PersonId == person.PersonId &&
                                ap.AllowanceTypeId == allowanceType.AllowanceTypeId &&
                                ap.Amount == record.Amount &&
                                ap.PaymentDate == record.PaymentDate);

                        if (existingPayment != null)
                        {
                            result.Warnings.Add($"Row {rowNumber}: Similar payment already exists for person '{person.FullName}'. Skipping.");
                            result.Failed++;
                            continue;
                        }

                        // Create payment
                        var payment = new AllowancePayment
                        {
                            PersonId = person.PersonId,
                            AllowanceTypeId = allowanceType.AllowanceTypeId,
                            ProjectId = person.ProjectId,
                            Amount = record.Amount,
                            PaymentStatusId = paymentStatus.PaymentStatusId,
                            PaymentDate = record.PaymentDate,
                            Remarks = record.Remarks,
                            Currency = "PKR",
                            PaymentMethod = "Bank Transfer",
                            CreatedBy = "System Import",
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        _db.AllowancePayments.Add(payment);
                        result.Successful++;
                    }
                    catch (Exception ex)
                    {
                        result.Failed++;
                        result.Errors.Add($"Row {rowNumber}: Error processing record - {ex.Message}");
                        _logger.LogError(ex, "Error processing allowance payment CSV import row {Row}", rowNumber);
                    }
                }

                if (result.Successful > 0)
                {
                    await _db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing allowance payments from CSV");
                result.Errors.Add($"CSV import failed: {ex.Message}");
            }

            return result;
        }

        public Task<MemoryStream> GenerateCsvTemplateAsync(string templateType)
        {
            var memoryStream = new MemoryStream();
            var writer = new StreamWriter(memoryStream);
            var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

            try
            {
                if (templateType == "affected-people")
                {
                    csv.WriteField("Full Name *");
                    csv.WriteField("Father/Husband Name");
                    csv.WriteField("CNIC/Passport");
                    csv.WriteField("Contact Phone");
                    csv.WriteField("Address");
                    csv.WriteField("Land Area (Acres)");
                    csv.WriteField("Land Location");
                    csv.WriteField("Property Type");
                    csv.WriteField("Community Name *");
                    csv.NextRecord();

                    // Sample data
                    csv.WriteField("Muhammad Ahmed");
                    csv.WriteField("Abdul Rehman");
                    csv.WriteField("12345-6789012-3");
                    csv.WriteField("0300-1234567");
                    csv.WriteField("Village ABC, Tehsil XYZ");
                    csv.WriteField("5.25");
                    csv.WriteField("Near Main Road");
                    csv.WriteField("Agricultural");
                    csv.WriteField("Community A");
                    csv.NextRecord();
                }
                else if (templateType == "allowance-payments")
                {
                    csv.WriteField("Person CNIC *");
                    csv.WriteField("Allowance Type Name *");
                    csv.WriteField("Amount *");
                    csv.WriteField("Payment Status");
                    csv.WriteField("Payment Date");
                    csv.WriteField("Remarks");
                    csv.NextRecord();

                    // Sample data
                    csv.WriteField("12345-6789012-3");
                    csv.WriteField("Resettlement Allowance");
                    csv.WriteField("50000");
                    csv.WriteField("Paid");
                    csv.WriteField(DateTime.Today.ToString("yyyy-MM-dd"));
                    csv.WriteField("First installment");
                    csv.NextRecord();
                }

                writer.Flush();
                memoryStream.Position = 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating CSV template: {TemplateType}", templateType);
                throw;
            }
            finally
            {
                writer?.Dispose();
                csv?.Dispose();
            }

            return Task.FromResult(memoryStream);
        }
    }
}