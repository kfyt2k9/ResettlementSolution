using ResettlementSolution.Models;
using System.Data;

namespace ResettlementSolution.Services
{
    public interface IReportingService
    {
        Task<ReportData> GenerateAffectedPeopleReportAsync(ReportFilter filter);
        Task<MemoryStream> GenerateAffectedPeopleExcelAsync(ReportFilter filter);
        Task<MemoryStream> GenerateAllowancePaymentsExcelAsync(ReportFilter filter);
        Task<MemoryStream> GenerateComprehensiveReportAsync(ReportFilter filter);
        Task<byte[]> GenerateCustomReportAsync<T>(IEnumerable<T> data, string worksheetName = "Report");
        Task<byte[]> GenerateDataTableReportAsync(DataTable dataTable, string worksheetName = "Data");
        Task<ProjectStatistics> GetProjectStatisticsAsync(int projectId);
        Task<List<CommunityStatistics>> GetCommunityStatisticsAsync(int projectId);
        Task<List<PaymentTrend>> GetPaymentTrendsAsync(int projectId, DateTime startDate, DateTime endDate);
    }
}