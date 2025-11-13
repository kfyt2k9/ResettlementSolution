using ResettlementSolution.Models;
using System.Data;

namespace ResettlementSolution.Services
{
    public interface IExcelService
    {
        Task<byte[]> GenerateExcelReportAsync<T>(IEnumerable<T> data, string worksheetName = "Report");
        Task<byte[]> GenerateExcelFromDataTableAsync(DataTable dataTable, string worksheetName = "Data");
        Task<MemoryStream> GenerateAffectedPeopleReportAsync(IEnumerable<AffectedPerson> people);
        Task<MemoryStream> GenerateAllowancePaymentsReportAsync(IEnumerable<AllowancePayment> payments);
        Task<MemoryStream> GenerateComprehensiveReportAsync(ReportData reportData);
    }
}