using ResettlementSolution.Data;
using ResettlementSolution.Models;
using Microsoft.EntityFrameworkCore;

namespace ResettlementSolution.Services
{
    public interface IProfileService
    {
        Task<PersonProfile?> GetPersonProfileAsync(int personId);
        Task<PersonProfile?> GetPersonProfileByCnicAsync(string cnic);
        Task<List<AffectedPerson>> SearchPeopleAsync(ProfileSearchFilter filter);
        Task<List<CombinedProfileResult>> SearchCombinedProfilesAsync(ProfileSearchFilter filter);
        Task<LandOwnerPaymentProfile?> GetLandOwnerPaymentProfileAsync(int landOwnerId);
        Task<byte[]> GenerateProfilePdfAsync(PersonProfile profile);
        Task<byte[]> GenerateLandOwnerProfilePdfAsync(ProjectLandOwner landOwner);
        Task<List<CombinedProfileResult>> QuickSearchAsync(string term);
        Task<ProfileStatistics> GetProfileStatisticsAsync();
    }

    public class ProfileService : IProfileService
    {
        private readonly ResettlementDbContext _db;
        private readonly ILogger<ProfileService> _logger;

        public ProfileService(ResettlementDbContext db, ILogger<ProfileService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<PersonProfile?> GetPersonProfileAsync(int personId)
        {
            try
            {
                var person = await _db.AffectedPeople
                    .Include(p => p.Community)
                    .Include(p => p.Project)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.AllowanceType)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.PaymentStatus)
                    .FirstOrDefaultAsync(p => p.PersonId == personId);

                if (person == null) return null;

                return new PersonProfile
                {
                    Person = person,
                    AllowancePayments = person.AllowancePayments?.Where(ap => !ap.IsDeleted).ToList() ?? new List<AllowancePayment>()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting person profile for ID: {PersonId}", personId);
                throw;
            }
        }

        public async Task<PersonProfile?> GetPersonProfileByCnicAsync(string cnic)
        {
            try
            {
                var person = await _db.AffectedPeople
                    .Include(p => p.Community)
                    .Include(p => p.Project)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.AllowanceType)
                    .Include(p => p.AllowancePayments!)
                        .ThenInclude(ap => ap.PaymentStatus)
                    .FirstOrDefaultAsync(p => p.GovernmentId == cnic);

                if (person == null) return null;

                return new PersonProfile
                {
                    Person = person,
                    AllowancePayments = person.AllowancePayments?.Where(ap => !ap.IsDeleted).ToList() ?? new List<AllowancePayment>()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting person profile by CNIC: {CNIC}", cnic);
                throw;
            }
        }

        public async Task<List<AffectedPerson>> SearchPeopleAsync(ProfileSearchFilter filter)
        {
            try
            {
                var query = _db.AffectedPeople
                    .Include(p => p.Community)
                    .Include(p => p.Project)
                    .Include(p => p.AllowancePayments!)
                    .AsQueryable();

                query = ApplyAffectedPersonFilters(query, filter);

                return await query
                    .OrderBy(p => p.FullName)
                    .Take(100)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching people with filter: {@Filter}", filter);
                throw;
            }
        }

        public async Task<List<CombinedProfileResult>> SearchCombinedProfilesAsync(ProfileSearchFilter filter)
        {
            try
            {
                var results = new List<CombinedProfileResult>();

                // Search Affected People
                if (filter.ProfileType == "all" || filter.ProfileType == "affected" || string.IsNullOrEmpty(filter.ProfileType))
                {
                    var affectedPeopleQuery = _db.AffectedPeople
                        .Include(p => p.Community)
                        .Include(p => p.Project)
                        .AsQueryable();

                    affectedPeopleQuery = ApplyAffectedPersonFilters(affectedPeopleQuery, filter);

                    var affectedPeople = await affectedPeopleQuery
                        .OrderBy(p => p.FullName)
                        .Take(100)
                        .ToListAsync();

                    results.AddRange(affectedPeople.Select(p => new CombinedProfileResult
                    {
                        Id = p.PersonId,
                        FullName = p.FullName,
                        FatherName = p.FatherName,
                        GovernmentId = p.GovernmentId,
                        ContactPhone = p.ContactPhone,
                        Address = p.Address,
                        ProfileType = "AffectedPerson",
                        Community = p.Community,
                        Project = p.Project,
                        LandArea = p.LandArea,
                        LandLocation = p.LandLocation,
                        PropertyType = p.PropertyType,
                        CreatedAt = p.CreatedAt,

                        // New properties from AffectedPerson
                        Gender = p.Gender,
                        DateOfBirth = p.DateOfBirth,
                        IsDeceased = p.IsDeceased,
                        DateOfDeath = p.DateOfDeath,
                        KhasraNo = p.KhasraNo,
                        RegisterNo = p.RegisterNo,
                        ItemNo = p.ItemNo,
                        DamagesDetails = p.DamagesDetails,
                        Remarks = p.Remarks,
                        ProfileImagePath = p.ProfileImagePath,

                        // Location properties for voucher integration
                        Tehsil = p.Tehsil,
                        District = p.District,
                        Village = p.Village,
                        Mauza = p.Mauza,
                        PatwariCircle = p.PatwariCircle
                    }));
                }

                // Search Land Owners
                if (filter.ProfileType == "all" || filter.ProfileType == "landowner" || string.IsNullOrEmpty(filter.ProfileType))
                {
                    var landOwnersQuery = _db.ProjectLandOwners
                        .Include(p => p.Project)
                        .Include(p => p.PaymentStatus)
                        .AsQueryable();

                    landOwnersQuery = ApplyLandOwnerFilters(landOwnersQuery, filter);

                    var landOwners = await landOwnersQuery
                        .OrderBy(p => p.FullName)
                        .Take(100)
                        .ToListAsync();

                    results.AddRange(landOwners.Select(p => new CombinedProfileResult
                    {
                        Id = p.LandOwnerId,
                        FullName = p.FullName,
                        FatherName = p.FatherName,
                        GovernmentId = p.GovernmentId,
                        ContactPhone = p.ContactPhone,
                        Address = p.Address,
                        ProfileType = "LandOwner",
                        Project = p.Project,
                        LandArea = p.LandArea,
                        LandLocation = p.LandLocation,
                        PropertyType = p.LandType,
                        CreatedAt = p.CreatedAt,
                        LandValue = p.LandValue,
                        PaidAmount = p.PaidAmount,
                        RemainingAmount = p.RemainingAmount,
                        PaymentStatus = p.PaymentStatus
                    }));
                }

                return results.OrderBy(r => r.FullName).Take(100).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching combined profiles with filter: {@Filter}", filter);
                throw;
            }
        }

        public async Task<LandOwnerPaymentProfile?> GetLandOwnerPaymentProfileAsync(int landOwnerId)
        {
            try
            {
                var landOwner = await _db.ProjectLandOwners
                    .Include(p => p.Project)
                    .Include(p => p.PaymentStatus)
                    .FirstOrDefaultAsync(p => p.LandOwnerId == landOwnerId);

                if (landOwner == null) return null;

                return new LandOwnerPaymentProfile
                {
                    LandOwner = landOwner,
                    TotalPaid = landOwner.PaidAmount,
                    TotalRemaining = landOwner.RemainingAmount,
                    PaymentStatus = landOwner.PaymentStatus
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting land owner payment profile for ID: {LandOwnerId}", landOwnerId);
                throw;
            }
        }

        private IQueryable<AffectedPerson> ApplyAffectedPersonFilters(IQueryable<AffectedPerson> query, ProfileSearchFilter filter)
        {
            // Project filter
            if (filter.ProjectId.HasValue)
            {
                query = query.Where(p => p.ProjectId == filter.ProjectId.Value);
            }

            // Search term filter
            if (!string.IsNullOrEmpty(filter.SearchTerm))
            {
                var searchTerm = filter.SearchTerm.ToLower();

                switch (filter.SearchType?.ToLower())
                {
                    case "name":
                        query = query.Where(p => p.FullName.ToLower().Contains(searchTerm));
                        break;
                    case "cnic":
                        query = query.Where(p => p.GovernmentId != null && p.GovernmentId.ToLower().Contains(searchTerm));
                        break;
                    case "community":
                        query = query.Where(p => p.Community != null && p.Community.Name.ToLower().Contains(searchTerm));
                        break;
                    case "khasra":
                        query = query.Where(p => p.KhasraNo.ToLower().Contains(searchTerm));
                        break;
                    default:
                        // Comprehensive search across multiple fields
                        query = query.Where(p =>
                            p.FullName.ToLower().Contains(searchTerm) ||
                            (p.FatherName != null && p.FatherName.ToLower().Contains(searchTerm)) ||
                            (p.GovernmentId != null && p.GovernmentId.ToLower().Contains(searchTerm)) ||
                            (p.Community != null && p.Community.Name.ToLower().Contains(searchTerm)) ||
                            p.KhasraNo.ToLower().Contains(searchTerm) ||
                            (p.LandLocation != null && p.LandLocation.ToLower().Contains(searchTerm)) ||
                            (p.RegisterNo != null && p.RegisterNo.ToLower().Contains(searchTerm)) ||
                            (p.ItemNo != null && p.ItemNo.ToLower().Contains(searchTerm)) ||
                            (p.Tehsil != null && p.Tehsil.ToLower().Contains(searchTerm)) ||
                            (p.District != null && p.District.ToLower().Contains(searchTerm)) ||
                            (p.Village != null && p.Village.ToLower().Contains(searchTerm)));
                        break;
                }
            }

            // Additional filters
            if (!string.IsNullOrEmpty(filter.Gender))
            {
                query = query.Where(p => p.Gender == filter.Gender);
            }

            if (!string.IsNullOrEmpty(filter.PropertyType))
            {
                query = query.Where(p => p.PropertyType == filter.PropertyType);
            }

            if (filter.IsDeceased.HasValue)
            {
                query = query.Where(p => p.IsDeceased == filter.IsDeceased.Value);
            }

            return query;
        }

        private IQueryable<ProjectLandOwner> ApplyLandOwnerFilters(IQueryable<ProjectLandOwner> query, ProfileSearchFilter filter)
        {
            // Project filter
            if (filter.ProjectId.HasValue)
            {
                query = query.Where(p => p.ProjectId == filter.ProjectId.Value);
            }

            // Search term filter
            if (!string.IsNullOrEmpty(filter.SearchTerm))
            {
                var searchTerm = filter.SearchTerm.ToLower();

                switch (filter.SearchType?.ToLower())
                {
                    case "name":
                        query = query.Where(p => p.FullName.ToLower().Contains(searchTerm));
                        break;
                    case "cnic":
                        query = query.Where(p => p.GovernmentId != null && p.GovernmentId.ToLower().Contains(searchTerm));
                        break;
                    case "location":
                        query = query.Where(p => p.LandLocation != null && p.LandLocation.ToLower().Contains(searchTerm));
                        break;
                    default:
                        // Comprehensive search for land owners
                        query = query.Where(p =>
                            p.FullName.ToLower().Contains(searchTerm) ||
                            (p.FatherName != null && p.FatherName.ToLower().Contains(searchTerm)) ||
                            (p.GovernmentId != null && p.GovernmentId.ToLower().Contains(searchTerm)) ||
                            (p.LandLocation != null && p.LandLocation.ToLower().Contains(searchTerm)));
                        break;
                }
            }

            return query;
        }

        public async Task<byte[]> GenerateProfilePdfAsync(PersonProfile profile)
        {
            try
            {
                var pdfContent = GenerateSimpleProfilePdfContent(profile);
                return await Task.FromResult(System.Text.Encoding.UTF8.GetBytes(pdfContent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating profile PDF for person: {PersonId}", profile.Person.PersonId);
                throw;
            }
        }

        public async Task<byte[]> GenerateLandOwnerProfilePdfAsync(ProjectLandOwner landOwner)
        {
            try
            {
                var pdfContent = GenerateSimpleLandOwnerPdfContent(landOwner);
                return await Task.FromResult(System.Text.Encoding.UTF8.GetBytes(pdfContent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating land owner profile PDF for ID: {LandOwnerId}", landOwner.LandOwnerId);
                throw;
            }
        }

        private string GenerateSimpleProfilePdfContent(PersonProfile profile)
        {
            var person = profile.Person;

            return $@"
PERSON PROFILE REPORT
=====================

Personal Information:
-------------------
Name: {person.FullName}
Father/Husband Name: {person.FatherName ?? "N/A"}
CNIC/Passport: {person.GovernmentId ?? "N/A"}
Gender: {person.Gender ?? "N/A"}
Date of Birth: {person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "N/A"}
Age: {person.Age ?? "N/A"}
Status: {person.Status}

Contact Information:
------------------
Phone: {person.ContactPhone ?? "N/A"}
Address: {person.Address ?? "N/A"}
Community: {person.Community?.Name ?? "N/A"}
Project: {person.Project?.Name ?? "N/A"}

Location Details:
----------------
Tehsil: {person.Tehsil ?? "N/A"}
District: {person.District ?? "N/A"}
Village: {person.Village ?? "N/A"}
Mauza: {person.Mauza ?? "N/A"}
Patwari Circle: {person.PatwariCircle ?? "N/A"}

Property Details:
----------------
Land Area: {(person.LandArea.HasValue ? person.LandArea.Value.ToString("F2") : "N/A")} Acres
Khasra No.: {person.KhasraNo}
Land Location: {person.LandLocation ?? "N/A"}
Property Type: {person.PropertyType ?? "N/A"}
Register No.: {person.RegisterNo ?? "N/A"}
Item No.: {person.ItemNo ?? "N/A"}

Additional Information:
----------------------
Damages Details: {person.DamagesDetails ?? "N/A"}
Remarks: {person.Remarks ?? "N/A"}
Is Deceased: {(person.IsDeceased ? "Yes" : "No")}
Date of Death: {person.DateOfDeath?.ToString("yyyy-MM-dd") ?? "N/A"}
Age at Death: {person.AgeAtDeath ?? "N/A"}

Allowance Summary:
-----------------
Total Allowances: Rs. {profile.TotalAllowances:N0}
Amount Received: Rs. {profile.TotalAllowancesReceived:N0}
Pending Amount: Rs. {profile.TotalAllowancesPending:N0}
Total Payments: {profile.PaymentCount}
Paid Payments: {profile.PaidPaymentCount}

Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}
";
        }

        private string GenerateSimpleLandOwnerPdfContent(ProjectLandOwner landOwner)
        {
            return $@"
LAND OWNER PROFILE REPORT
=========================

Personal Information:
-------------------
Name: {landOwner.FullName}
Father Name: {landOwner.FatherName ?? "N/A"}
CNIC: {landOwner.GovernmentId ?? "N/A"}
Contact: {landOwner.ContactPhone ?? "N/A"}
Address: {landOwner.Address ?? "N/A"}

Land Details:
------------
Land Area: {landOwner.LandArea.ToString("F2")} Acres
Land Location: {landOwner.LandLocation}
Land Type: {landOwner.LandType}
Land Value: Rs. {landOwner.LandValue.ToString("N0")}

Payment Information:
-------------------
Paid Amount: Rs. {landOwner.PaidAmount.ToString("N0")}
Remaining Amount: Rs. {landOwner.RemainingAmount.ToString("N0")}
Payment Status: {landOwner.PaymentStatus?.Name ?? "N/A"}

Project Information:
------------------
Project: {landOwner.Project?.Name ?? "N/A"}
Registration Date: {landOwner.CreatedAt:yyyy-MM-dd}
Remarks: {landOwner.Remarks ?? "N/A"}

Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}
";
        }

        public async Task<List<CombinedProfileResult>> QuickSearchAsync(string term)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
                {
                    return new List<CombinedProfileResult>();
                }

                var filter = new ProfileSearchFilter
                {
                    SearchTerm = term,
                    ProfileType = "all"
                };

                return await SearchCombinedProfilesAsync(filter);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in quick search for term: {Term}", term);
                throw;
            }
        }

        public async Task<ProfileStatistics> GetProfileStatisticsAsync()
        {
            try
            {
                var affectedPeopleCount = await _db.AffectedPeople.CountAsync();
                var landOwnersCount = await _db.ProjectLandOwners.CountAsync();
                var totalProfiles = affectedPeopleCount + landOwnersCount;

                // Get payment statistics
                var totalAllowances = await _db.AllowancePayments
                    .Where(ap => !ap.IsDeleted)
                    .Where(ap => ap.PaymentStatus != null && ap.PaymentStatus.Name == "Paid")
                    .SumAsync(ap => (decimal?)ap.Amount) ?? 0m;

                var totalLandPayments = await _db.ProjectLandOwners
                    .SumAsync(lo => (decimal?)lo.PaidAmount) ?? 0m;

                return new ProfileStatistics
                {
                    TotalProfiles = totalProfiles,
                    AffectedPeopleCount = affectedPeopleCount,
                    LandOwnersCount = landOwnersCount,
                    TotalAllowancesPaid = totalAllowances,
                    TotalLandPayments = totalLandPayments,
                    LastUpdated = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting profile statistics");
                throw;
            }
        }
    }

    // Additional supporting class for statistics
    public class ProfileStatistics
    {
        public int TotalProfiles { get; set; }
        public int AffectedPeopleCount { get; set; }
        public int LandOwnersCount { get; set; }
        public decimal TotalAllowancesPaid { get; set; }
        public decimal TotalLandPayments { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}