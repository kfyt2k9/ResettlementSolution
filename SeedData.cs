using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResettlementSolution.Models;

namespace ResettlementSolution.Data
{
    public class SeedData
    {
        public static async Task EnsureSeedDataAsync(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ResettlementDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<SeedData>>();

            try
            {
                logger.LogInformation("=== STARTING DATABASE SEEDING ===");

                // ✅ REMOVED: Database creation and migration calls (already handled in Program.cs)
                // Just proceed with seeding data

                // Rest of your seeding code...
                var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                await SeedRoles(roleMgr, logger);
                await SeedAdminUser(userMgr, configuration, logger);
                await SeedViewerUser(userMgr, configuration, logger);
                await SeedApplicationData(context, configuration, logger);
                // ✅ ADD VOUCHER SEEDING
                await SeedVoucherData(context, configuration, logger);
                logger.LogInformation("=== DATABASE SEEDING COMPLETED SUCCESSFULLY ===");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Database seeding failed");
                throw;
            }
        }

        private static async Task SeedRoles(RoleManager<IdentityRole> roleMgr, ILogger<SeedData> logger)
        {
            string[] roles = new[] { "Admin", "Viewer" };

            foreach (var role in roles)
            {
                if (!await roleMgr.RoleExistsAsync(role))
                {
                    var result = await roleMgr.CreateAsync(new IdentityRole(role));
                    if (result.Succeeded)
                    {
                        logger.LogInformation("✅ Created role: {Role}", role);
                    }
                    else
                    {
                        logger.LogError("❌ Failed to create role {Role}: {Errors}",
                            role, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
                else
                {
                    logger.LogInformation("✅ Role already exists: {Role}", role);
                }
            }
        }

        private static async Task SeedAdminUser(UserManager<ApplicationUser> userMgr, IConfiguration configuration, ILogger<SeedData> logger)
        {
            var adminEmail = configuration["AdminSeed:Email"] ?? "admin@resettlement.com";
            var adminPassword = configuration["AdminSeed:Password"] ?? "Admin123!#";

            logger.LogInformation("🔧 Seeding admin user: {Email}", adminEmail);

            try
            {
                // Check if user exists
                var admin = await userMgr.FindByEmailAsync(adminEmail);
                if (admin == null)
                {
                    logger.LogInformation("Creating new admin user...");

                    admin = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        DisplayName = "System Administrator",
                        EmailConfirmed = true,
                        PhoneNumberConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var createResult = await userMgr.CreateAsync(admin, adminPassword);

                    if (createResult.Succeeded)
                    {
                        logger.LogInformation("✅ Admin user created successfully");

                        // Add to Admin role
                        var roleResult = await userMgr.AddToRoleAsync(admin, "Admin");
                        if (roleResult.Succeeded)
                        {
                            logger.LogInformation("✅ Admin user added to Admin role");
                        }
                        else
                        {
                            logger.LogError("❌ Failed to add admin user to role: {Errors}",
                                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                        }

                        // Also add to Viewer role for access to all features
                        await userMgr.AddToRoleAsync(admin, "Viewer");
                    }
                    else
                    {
                        var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                        logger.LogError("❌ Failed to create admin user: {Errors}", errors);
                        throw new Exception($"Failed to create admin user: {errors}");
                    }
                }
                else
                {
                    logger.LogInformation("✅ Admin user already exists");

                    // Update existing user with new properties if they're null/default
                    if (string.IsNullOrEmpty(admin.DisplayName))
                        admin.DisplayName = "System Administrator";

                    admin.IsActive = true;
                    admin.UpdatedAt = DateTime.UtcNow;

                    await userMgr.UpdateAsync(admin);

                    // Ensure the user is in the Admin role
                    var isInAdminRole = await userMgr.IsInRoleAsync(admin, "Admin");
                    if (!isInAdminRole)
                    {
                        await userMgr.AddToRoleAsync(admin, "Admin");
                        logger.LogInformation("✅ Added existing admin user to Admin role");
                    }

                    // Ensure the user is in the Viewer role
                    var isInViewerRole = await userMgr.IsInRoleAsync(admin, "Viewer");
                    if (!isInViewerRole)
                    {
                        await userMgr.AddToRoleAsync(admin, "Viewer");
                        logger.LogInformation("✅ Added existing admin user to Viewer role");
                    }

                    // Reset password to ensure we know it
                    var token = await userMgr.GeneratePasswordResetTokenAsync(admin);
                    var resetResult = await userMgr.ResetPasswordAsync(admin, token, adminPassword);
                    if (resetResult.Succeeded)
                    {
                        logger.LogInformation("✅ Admin password reset to default");
                    }
                    else
                    {
                        logger.LogWarning("⚠️ Could not reset admin password (may be already correct)");
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Failed to seed admin user");
                throw;
            }
        }

        private static async Task SeedViewerUser(UserManager<ApplicationUser> userMgr, IConfiguration configuration, ILogger<SeedData> logger)
        {
            var viewerEmail = configuration["ViewerSeed:Email"] ?? "viewer@resettlement.com";
            var viewerPassword = configuration["ViewerSeed:Password"] ?? "Viewer123!#";

            logger.LogInformation("🔧 Seeding viewer user: {Email}", viewerEmail);

            try
            {
                // Check if viewer user exists
                var viewer = await userMgr.FindByEmailAsync(viewerEmail);
                if (viewer == null)
                {
                    logger.LogInformation("Creating new viewer user...");

                    viewer = new ApplicationUser
                    {
                        UserName = viewerEmail,
                        Email = viewerEmail,
                        DisplayName = "Viewer User",
                        EmailConfirmed = true,
                        PhoneNumberConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var createResult = await userMgr.CreateAsync(viewer, viewerPassword);

                    if (createResult.Succeeded)
                    {
                        logger.LogInformation("✅ Viewer user created successfully");

                        // Add to Viewer role only
                        var roleResult = await userMgr.AddToRoleAsync(viewer, "Viewer");
                        if (roleResult.Succeeded)
                        {
                            logger.LogInformation("✅ Viewer user added to Viewer role");
                        }
                        else
                        {
                            logger.LogError("❌ Failed to add viewer user to role: {Errors}",
                                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                        }
                    }
                    else
                    {
                        var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                        logger.LogError("❌ Failed to create viewer user: {Errors}", errors);
                    }
                }
                else
                {
                    logger.LogInformation("✅ Viewer user already exists");

                    // Update existing user with new properties if they're null/default
                    if (string.IsNullOrEmpty(viewer.DisplayName))
                        viewer.DisplayName = "Viewer User";

                    viewer.IsActive = true;
                    viewer.UpdatedAt = DateTime.UtcNow;

                    await userMgr.UpdateAsync(viewer);

                    // Ensure the user is only in Viewer role (remove from Admin if accidentally added)
                    var isInViewerRole = await userMgr.IsInRoleAsync(viewer, "Viewer");
                    if (!isInViewerRole)
                    {
                        await userMgr.AddToRoleAsync(viewer, "Viewer");
                        logger.LogInformation("✅ Added existing viewer user to Viewer role");
                    }

                    // Remove from Admin role if present
                    var isInAdminRole = await userMgr.IsInRoleAsync(viewer, "Admin");
                    if (isInAdminRole)
                    {
                        await userMgr.RemoveFromRoleAsync(viewer, "Admin");
                        logger.LogInformation("✅ Removed viewer user from Admin role");
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Failed to seed viewer user");
            }
        }

        private static async Task SeedApplicationData(ResettlementDbContext context, IConfiguration configuration, ILogger<SeedData> logger)
        {
            try
            {
                var adminEmail = configuration["AdminSeed:Email"] ?? "admin@resettlement.com";

                // Seed payment statuses
                if (!await context.PaymentStatuses.AnyAsync())
                {
                    context.PaymentStatuses.AddRange(
                        new PaymentStatus { Name = "Pending", Description = "Payment is pending", Color = "yellow" },
                        new PaymentStatus { Name = "Approved", Description = "Payment approved but not paid", Color = "blue" },
                        new PaymentStatus { Name = "Paid", Description = "Payment has been made", Color = "green" },
                        new PaymentStatus { Name = "Rejected", Description = "Payment rejected", Color = "red" },
                        new PaymentStatus { Name = "Held", Description = "Payment held for review", Color = "orange" },
                        new PaymentStatus { Name = "Cancelled", Description = "Payment cancelled", Color = "gray" }
                    );
                    await context.SaveChangesAsync();
                    logger.LogInformation("✅ Seeded payment statuses");
                }

                // Seed projects
                if (!await context.Projects.AnyAsync())
                {
                    var projects = new List<Project>
                    {
                        new Project
                        {
                            Name = "765/220kV Grid Station Mansehra",
                            Code = "GS-MANS-001",
                            Location = "Mansehra District, KPK",
                            Description = "Construction of 765/220kV Grid Station with transmission lines",
                            CreatedBy = adminEmail,
                            CreatedAt = DateTime.UtcNow.AddDays(-30)
                        },
                        new Project
                        {
                            Name = "Urban Renewal Project Islamabad",
                            Code = "URB-ISB-002",
                            Location = "Islamabad Capital Territory",
                            Description = "Urban renewal and infrastructure development in sector G-10",
                            CreatedBy = adminEmail,
                            CreatedAt = DateTime.UtcNow.AddDays(-15)
                        },
                        new Project
                        {
                            Name = "Industrial Zone Karachi",
                            Code = "IND-KHI-003",
                            Location = "Karachi, Sindh",
                            Description = "Development of new industrial zone with residential facilities",
                            CreatedBy = adminEmail,
                            CreatedAt = DateTime.UtcNow.AddDays(-7)
                        }
                    };

                    context.Projects.AddRange(projects);
                    await context.SaveChangesAsync();
                    logger.LogInformation("✅ Seeded {Count} projects", projects.Count);

                    // Seed communities for each project
                    foreach (var project in projects)
                    {
                        var communities = new List<Community>();

                        if (project.Name.Contains("Mansehra"))
                        {
                            communities.AddRange(new[]
                            {
                                new Community { Name = "Community A - Mansehra", Description = "Main affected community near grid station", ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                new Community { Name = "Community B - Mansehra", Description = "Secondary community along transmission line", ProjectId = project.ProjectId, CreatedBy = adminEmail }
                            });
                        }
                        else if (project.Name.Contains("Islamabad"))
                        {
                            communities.AddRange(new[]
                            {
                                new Community { Name = "Sector G-10 Residents", Description = "Residential area affected by urban renewal", ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                new Community { Name = "Commercial Area", Description = "Business establishments in renewal zone", ProjectId = project.ProjectId, CreatedBy = adminEmail }
                            });
                        }
                        else if (project.Name.Contains("Karachi"))
                        {
                            communities.AddRange(new[]
                            {
                                new Community { Name = "Industrial Workers Colony", Description = "Residential colony for industrial workers", ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                new Community { Name = "Local Land Owners", Description = "Original land owners of industrial zone", ProjectId = project.ProjectId, CreatedBy = adminEmail }
                            });
                        }

                        context.Communities.AddRange(communities);
                        await context.SaveChangesAsync();
                        logger.LogInformation("✅ Seeded {Count} communities for project {Project}", communities.Count, project.Name);

                        // Seed affected people for each community
                        var affectedPeople = new List<AffectedPerson>();
                        var allowanceTypes = new List<AllowanceType>();

                        foreach (var community in communities)
                        {
                            // Create allowance types for the project
                            if (!allowanceTypes.Any())
                            {
                                allowanceTypes.AddRange(new[]
                                {
                                    new AllowanceType { Name = "Livelihood Allowance", Description = "Compensation for loss of livelihood", DefaultAmount = 50000, ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                    new AllowanceType { Name = "Relocation Allowance", Description = "Assistance for relocation expenses", DefaultAmount = 100000, ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                    new AllowanceType { Name = "Temporary Shelter", Description = "Temporary housing assistance", DefaultAmount = 75000, ProjectId = project.ProjectId, CreatedBy = adminEmail },
                                    new AllowanceType { Name = "Agricultural Loss", Description = "Compensation for agricultural land", DefaultAmount = 150000, ProjectId = project.ProjectId, CreatedBy = adminEmail }
                                });
                                context.AllowanceTypes.AddRange(allowanceTypes);
                                await context.SaveChangesAsync();
                            }

                            // Create affected people
                            for (int i = 1; i <= 3; i++) // Create 3 people per community for sample
                            {
                                var person = new AffectedPerson
                                {
                                    FullName = $"{community.Name} Person {i}",
                                    FatherName = $"Father of Person {i}",
                                    GovernmentId = $"12345-67890{i:00}",
                                    ContactPhone = $"+92300-12345{i:00}",
                                    Address = $"Sample Address {i}, {community.Name}",
                                    LandArea = 2.5m + (i * 0.5m),
                                    KhasraNo = $"KH-{project.ProjectId:000}-{community.CommunityId:00}-{i:00}",
                                    LandLocation = $"Plot {i}, {community.Name}",
                                    PropertyType = i % 2 == 0 ? "Residential" : "Agricultural",
                                    RegisterNo = i % 2 == 0 ? $"REG-{i:000}" : null,
                                    ItemNo = i % 3 == 0 ? $"ITEM-{i:000}" : null,
                                    DamagesDetails = i % 2 == 0 ? "Minor structural damages" : null,
                                    Remarks = i % 3 == 0 ? "Requires follow-up" : null,
                                    Gender = i % 2 == 0 ? "Male" : "Female",
                                    DateOfBirth = DateTime.UtcNow.AddYears(-40 + i).AddMonths(-i).AddDays(-i * 5),
                                    IsDeceased = i == 2, // Make the 3rd person deceased as sample
                                    DateOfDeath = i == 2 ? DateTime.UtcNow.AddMonths(-2) : null,
                                    ProfileImagePath = i == 1 ? "/images/profile-sample.jpg" : null,
                                    CommunityId = community.CommunityId,
                                    ProjectId = project.ProjectId,
                                    CreatedBy = adminEmail,
                                    CreatedAt = DateTime.UtcNow.AddDays(-i)
                                };
                            }
                        }

                        context.AffectedPeople.AddRange(affectedPeople);
                        await context.SaveChangesAsync();
                        logger.LogInformation("✅ Seeded {Count} affected people for project {Project}", affectedPeople.Count, project.Name);

                        // Seed land owners for projects that involve land acquisition
                        if (project.Name.Contains("Mansehra") || project.Name.Contains("Karachi"))
                        {
                            var landOwners = new List<ProjectLandOwner>();
                            var paymentStatuses = await context.PaymentStatuses.ToListAsync();
                            var pendingStatus = paymentStatuses.First(ps => ps.Name == "Pending");
                            var paidStatus = paymentStatuses.First(ps => ps.Name == "Paid");

                            for (int i = 1; i <= 2; i++)
                            {
                                var landValue = 5000000m + (i * 1000000m);
                                var paidAmount = i == 1 ? landValue : landValue * 0.5m; // First owner paid fully, second partially

                                landOwners.Add(new ProjectLandOwner
                                {
                                    FullName = $"Land Owner {i} - {project.Name}",
                                    FatherName = $"Father of Land Owner {i}",
                                    GovernmentId = $"54321-09876{i:00}",
                                    ContactPhone = $"+92300-54321{i:00}",
                                    Address = $"Land Owner Address {i}, {project.Location}",
                                    LandArea = 10m + (i * 2m),
                                    LandLocation = $"Agricultural Land Plot {i}, {project.Location}",
                                    LandType = "Agricultural",
                                    LandValue = landValue,
                                    PaidAmount = i == 1 ? landValue : landValue * 0.5m, // Make sure this is set
                                    RemainingAmount = landValue - paidAmount,
                                    PaymentStatusId = i == 1 ? paidStatus.PaymentStatusId : pendingStatus.PaymentStatusId,
                                    ProjectId = project.ProjectId,
                                    CreatedBy = adminEmail,
                                    CreatedAt = DateTime.UtcNow.AddDays(-i)
                                });
                            }

                            context.ProjectLandOwners.AddRange(landOwners);
                            await context.SaveChangesAsync();
                            logger.LogInformation("✅ Seeded {Count} land owners for project {Project}", landOwners.Count, project.Name);
                        }
                    }
                }

                logger.LogInformation("✅ Application data seeded successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Failed to seed application data");
                throw;
            }
        }

        // Add this method to your existing SeedData class
        private static async Task SeedVoucherData(ResettlementDbContext context, IConfiguration configuration, ILogger<SeedData> logger)
        {
            try
            {
                var adminEmail = configuration["AdminSeed:Email"] ?? "admin@resettlement.com";

                // Check if any vouchers exist
                if (!await context.Vouchers.AnyAsync())
                {
                    var projects = await context.Projects.ToListAsync();
                    var allowanceTypes = await context.AllowanceTypes.ToListAsync();
                    var paymentStatus = await context.PaymentStatuses.FirstOrDefaultAsync(ps => ps.Name == "Paid");

                    // Check if we have projects and allowance types before proceeding
                    if (!projects.Any())
                    {
                        logger.LogWarning("⚠️ No projects found for voucher seeding");
                        return;
                    }

                    if (!allowanceTypes.Any())
                    {
                        logger.LogWarning("⚠️ No allowance types found for voucher seeding");
                        return;
                    }

                    foreach (var project in projects)
                    {
                        // Use FirstOrDefault() instead of First() to avoid exceptions
                        var firstAllowanceType = allowanceTypes.FirstOrDefault();
                        if (firstAllowanceType == null)
                        {
                            logger.LogWarning("⚠️ No allowance types available for project {ProjectName}", project.Name);
                            continue;
                        }

                        // Create sample vouchers for each project
                        var voucher = new Voucher
                        {
                            VoucherNumber = $"VOUCH-{project.Code}-001",
                            ProjectId = project.ProjectId,
                            AllowanceTypeId = firstAllowanceType.AllowanceTypeId,
                            VoucherType = "Individual",
                            Status = "Generated",
                            TotalPersons = 3,
                            TotalAmount = 450000,
                            VoucherDate = DateTime.UtcNow.AddDays(-10),
                            Remarks = "Sample voucher for demonstration",
                            CreatedBy = adminEmail,
                            CreatedAt = DateTime.UtcNow.AddDays(-10),
                            UpdatedAt = DateTime.UtcNow.AddDays(-10)
                        };

                        context.Vouchers.Add(voucher);
                    }

                    await context.SaveChangesAsync();
                    logger.LogInformation("✅ Seeded {Count} sample vouchers", projects.Count);
                }
                else
                {
                    logger.LogInformation("✅ Vouchers already exist, skipping voucher seeding");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Failed to seed voucher data");
                // Don't throw here to allow other seeding to continue
            }
        }
    }
}