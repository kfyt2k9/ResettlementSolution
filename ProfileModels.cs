using System.ComponentModel.DataAnnotations;

namespace ResettlementSolution.Models
{
    public class PersonProfile
    {
        public AffectedPerson Person { get; set; } = new();
        public List<AllowancePayment> AllowancePayments { get; set; } = new();

        // Updated properties to match AffectedPerson computed properties
        public decimal TotalAllowancesReceived => AllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Paid").Sum(ap => ap.Amount);
        public decimal TotalAllowancesPending => AllowancePayments.Where(ap => ap.PaymentStatus?.Name == "Pending").Sum(ap => ap.Amount);
        public decimal TotalAllowances => AllowancePayments.Sum(ap => ap.Amount);
        public int PaymentCount => AllowancePayments.Count;
        public int PaidPaymentCount => AllowancePayments.Count(ap => ap.PaymentStatus?.Name == "Paid");

        // Add new properties from AffectedPerson
        public string Status => Person.IsDeceased ? "Deceased" : "Active";
        public string? Age => Person.Age;
        public string? AgeAtDeath => Person.AgeAtDeath;
        public string StatusColor => Person.GetStatusColor();
        public string StatusBadgeClass => Person.GetStatusBadgeClass();
        public string DisplayImage => Person.GetDisplayImage();
        public bool HasPayments => Person.HasAllowancePayments();

        // NEW: Location properties for voucher integration
        public string? Tehsil => Person.Tehsil;
        public string? District => Person.District;
        public string? Village => Person.Village;
        public string? Mauza => Person.Mauza;
        public string? PatwariCircle => Person.PatwariCircle;
        public string FullLocation => Person.FullLocation;
        public string LandDescription => Person.LandDescription;
    }

    public class CombinedProfileResult
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? FatherName { get; set; }
        public string? GovernmentId { get; set; }
        public string? ContactPhone { get; set; }
        public string? Address { get; set; }
        public string? ProfileType { get; set; } // "AffectedPerson" or "LandOwner"
        public Community? Community { get; set; }
        public Project? Project { get; set; }
        public decimal? LandArea { get; set; }
        public string? LandLocation { get; set; }
        public string? PropertyType { get; set; }
        public DateTime CreatedAt { get; set; }

        // Enhanced location properties
        public string? Tehsil { get; set; }
        public string? District { get; set; }
        public string? Village { get; set; }
        public string? Mauza { get; set; }
        public string? PatwariCircle { get; set; }

        // New properties from AffectedPerson
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public bool IsDeceased { get; set; }
        public DateTime? DateOfDeath { get; set; }
        public string? KhasraNo { get; set; }
        public string? RegisterNo { get; set; }
        public string? ItemNo { get; set; }
        public string? DamagesDetails { get; set; }
        public string? Remarks { get; set; }
        public string? ProfileImagePath { get; set; }

        // Computed properties
        public string? Age
        {
            get
            {
                if (IsDeceased || !DateOfBirth.HasValue) return null;
                var today = DateTime.Today;
                var birthDate = DateOfBirth.Value;

                int years = today.Year - birthDate.Year;
                int months = today.Month - birthDate.Month;
                int days = today.Day - birthDate.Day;

                if (days < 0)
                {
                    months--;
                    days += DateTime.DaysInMonth(today.Year, today.Month == 1 ? 12 : today.Month - 1);
                }
                if (months < 0)
                {
                    years--;
                    months += 12;
                }
                return $"{years} years, {months} months, {days} days";
            }
        }

        public string Status => IsDeceased ? "Deceased" : "Active";

        // NEW: Computed location properties
        public string FullLocation => $"{Village ?? "Unknown"}, {Tehsil ?? "N/A"}, {District ?? "N/A"}";

        // Land Owner specific properties
        public decimal? LandValue { get; set; }
        public decimal? PaidAmount { get; set; }
        public decimal? RemainingAmount { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
    }


    public class LandOwnerPaymentProfile
    {
        public ProjectLandOwner LandOwner { get; set; } = new();
        public decimal TotalPaid { get; set; }
        public decimal TotalRemaining { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
    }

    public class ProfileSearchFilter
    {
        public string? SearchTerm { get; set; }
        public string? SearchType { get; set; } // "name", "cnic", "community", "khasra"
        public int? ProjectId { get; set; }
        public string? ProfileType { get; set; } // "all", "affected", "landowner"
        public string? Gender { get; set; }
        public string? PropertyType { get; set; }
        public bool? IsDeceased { get; set; }
    }

    public class UpdatePaymentStatusRequest
    {
        public string ProfileType { get; set; } = string.Empty;
        public int ProfileId { get; set; }
        public int? PaymentId { get; set; }
        public int NewStatusId { get; set; }
        public decimal? Amount { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string? Remarks { get; set; }
    }

    public class PaymentHistoryItem
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }

    public class BulkProfileUpdateRequest
    {
        public List<string> ProfileIds { get; set; } = new();
        public string UpdateType { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
    }
}