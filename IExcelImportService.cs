using ResettlementSolution.Models;

namespace ResettlementSolution.Services
{
    public interface IExcelImportService
    {
        Task<ImportResult> ImportAffectedPeopleAsync(Stream fileStream, string projectCode);
        Task<ImportResult> ImportAllowancePaymentsAsync(Stream fileStream);
        Task<MemoryStream> GenerateTemplateAsync(string templateType);
        Task<ImportResult> ImportAffectedPeopleFromCsvAsync(Stream fileStream, string projectCode);
        Task<ImportResult> ImportAllowancePaymentsFromCsvAsync(Stream fileStream);
        Task<MemoryStream> GenerateCsvTemplateAsync(string templateType);
    }
}