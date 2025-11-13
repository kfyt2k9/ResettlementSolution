using System.ComponentModel.DataAnnotations;

namespace ResettlementSolution.Models
{
    // Report Models Only - Remove any duplicate classes
    public class ReportFilter
    {
        public int? ProjectId { get; set; }
        public int? CommunityId { get; set; }
        public string? PropertyType { get; set; }
        public bool? HasAllowances { get; set; }
        public string? ReportType { get; set; } // "preview", "excel", "pdf"
    }

    public class ReportData
    {
        public List<AffectedPerson> AffectedPeople { get; set; } = new();
        public ReportStatistics Statistics { get; set; } = new();
        public List<CommunityBreakdown> CommunityBreakdown { get; set; } = new();
    }

    public class ReportStatistics
    {
        public int TotalPeople { get; set; }
        public int TotalCommunities { get; set; }
        public decimal TotalAllowanceAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal AverageLandArea { get; set; }
    }

    public class CommunityBreakdown
    {
        public string CommunityName { get; set; } = string.Empty;
        public int PeopleCount { get; set; }
        public decimal TotalAllowances { get; set; }
        public decimal AverageLandArea { get; set; }
    }
}