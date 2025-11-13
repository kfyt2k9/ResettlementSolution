using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ResettlementSolution.Models;

namespace ResettlementSolution.Data
{
    public class ResettlementDbContext : IdentityDbContext<ApplicationUser>
    {
        public ResettlementDbContext(DbContextOptions<ResettlementDbContext> options) : base(options) { }

        // DbSets for all entities
        public DbSet<Project> Projects { get; set; } = null!;
        public DbSet<AffectedPerson> AffectedPeople { get; set; } = null!;
        public DbSet<PaymentStatus> PaymentStatuses { get; set; } = null!;
        public DbSet<ResettlementPayment> ResettlementPayments { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<Community> Communities { get; set; } = null!;
        public DbSet<AllowanceType> AllowanceTypes { get; set; } = null!;
        public DbSet<AllowancePayment> AllowancePayments { get; set; } = null!;
        public DbSet<ProjectLandOwner> ProjectLandOwners { get; set; } = null!;
        public DbSet<ContactMessage> ContactMessages { get; set; } = null!;
        public DbSet<CustomField> CustomFields { get; set; } = null!;
        public DbSet<LandOwnerCustomValue> LandOwnerCustomValues { get; set; } = null!;
        public DbSet<Voucher> Vouchers { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Project Configuration
            builder.Entity<Project>(entity =>
            {
                entity.HasKey(p => p.ProjectId);
                entity.HasIndex(p => p.Name);
                entity.HasIndex(p => p.Code).IsUnique();

                entity.Property(p => p.Name)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(p => p.Code)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(p => p.Location)
                    .HasMaxLength(150);

                entity.Property(p => p.Description);

                entity.Property(p => p.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(p => p.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Soft delete properties
                entity.Property(p => p.IsDeleted)
                    .HasDefaultValue(false);

                entity.Property(p => p.DeletedAt);

                entity.Property(p => p.DeletedBy)
                    .HasMaxLength(100);
            });

            // AffectedPerson Configuration
            builder.Entity<AffectedPerson>(entity =>
            {
                entity.HasKey(a => a.PersonId);
                entity.HasIndex(a => a.FullName);
                entity.HasIndex(a => a.ProjectId);
                entity.HasIndex(a => a.CommunityId);
                entity.HasIndex(a => a.KhasraNo);

                entity.Property(a => a.FullName)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(a => a.ContactPhone)
                    .HasMaxLength(50);

                entity.Property(a => a.Address)
                    .HasMaxLength(250);

                entity.Property(a => a.GovernmentId)
                    .HasMaxLength(50);

                entity.Property(a => a.FatherName)
                    .HasMaxLength(150);

                entity.Property(a => a.LandArea)
                    .HasPrecision(18, 2);

                entity.Property(a => a.KhasraNo)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.LandLocation)
                    .HasMaxLength(500);

                entity.Property(a => a.PropertyType)
                    .HasMaxLength(50);

                entity.Property(a => a.DamagesDetails)
                    .HasMaxLength(1000);

                entity.Property(a => a.RegisterNo)
                    .HasMaxLength(50);

                entity.Property(a => a.ItemNo)
                    .HasMaxLength(50);

                entity.Property(a => a.ProfileImagePath)
                    .HasMaxLength(255);

                entity.Property(a => a.DateOfBirth)
                    .HasColumnType("date");

                entity.Property(a => a.Gender)
                    .HasMaxLength(10);

                entity.Property(a => a.IsDeceased)
                    .HasDefaultValue(false);

                entity.Property(a => a.DateOfDeath)
                    .HasColumnType("date");

                entity.Property(a => a.Remarks)
                    .HasMaxLength(500);

                entity.Property(a => a.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(a => a.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relationships
                entity.HasOne(a => a.Project)
                      .WithMany()
                      .HasForeignKey(a => a.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Community)
                      .WithMany(c => c.AffectedPeople)
                      .HasForeignKey(a => a.CommunityId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // PaymentStatus Configuration
            builder.Entity<PaymentStatus>(entity =>
            {
                entity.HasKey(ps => ps.PaymentStatusId);

                entity.Property(ps => ps.Name)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(ps => ps.Description)
                    .HasMaxLength(200);

                entity.Property(ps => ps.Color)
                    .HasMaxLength(20);
            });

            // ResettlementPayment Configuration
            builder.Entity<ResettlementPayment>(entity =>
            {
                entity.HasKey(p => p.PaymentId);
                entity.HasIndex(p => p.CreatedAt);
                entity.HasIndex(p => p.PersonId);
                entity.HasIndex(p => p.ProjectId);
                entity.HasIndex(p => p.PaymentStatusId);

                entity.Property(p => p.Amount)
                    .HasPrecision(18, 2);

                entity.Property(p => p.PaymentType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(p => p.Currency)
                    .HasMaxLength(10)
                    .HasDefaultValue("PKR");

                entity.Property(p => p.Notes);

                entity.Property(p => p.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(p => p.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(p => p.IsDeleted)
                    .HasDefaultValue(false);

                // Relationships
                entity.HasOne(p => p.Person)
                      .WithMany()
                      .HasForeignKey(p => p.PersonId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Project)
                      .WithMany()
                      .HasForeignKey(p => p.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.PaymentStatus)
                      .WithMany()
                      .HasForeignKey(p => p.PaymentStatusId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // ApplicationUser Configuration
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.DisplayName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(u => u.LastLoginAt);

                entity.Property(u => u.IsActive)
                    .HasDefaultValue(true);

                entity.Property(u => u.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(u => u.UpdatedAt);

                entity.Property(u => u.Department)
                    .HasMaxLength(200);

                entity.Property(u => u.Position)
                    .HasMaxLength(100);

                // Remove PhoneNumber configuration as it's already in base IdentityUser
                // entity.Property(u => u.PhoneNumber)
                //     .HasMaxLength(20);

                // Index for better performance
                entity.HasIndex(u => u.Email);
                entity.HasIndex(u => u.DisplayName);
                entity.HasIndex(u => u.IsActive);
            });

            // AuditLog Configuration
            builder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.AuditLogId);
                entity.HasIndex(a => a.EntityType);
                entity.HasIndex(a => a.EntityId);
                entity.HasIndex(a => a.PerformedAt);
                entity.HasIndex(a => a.PerformedBy);

                entity.Property(a => a.EntityType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.EntityId)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.Action)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(a => a.PerformedBy)
                    .HasMaxLength(100);

                entity.Property(a => a.IpAddress)
                    .HasMaxLength(45);

                entity.Property(a => a.Details);

                entity.Property(a => a.PerformedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // Community Configuration
            builder.Entity<Community>(entity =>
            {
                entity.HasKey(c => c.CommunityId);
                entity.HasIndex(c => c.Name);
                entity.HasIndex(c => c.ProjectId);

                entity.Property(c => c.Name)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(c => c.Description)
                    .HasMaxLength(500);

                entity.Property(c => c.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(c => c.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.Project)
                      .WithMany(p => p.Communities)
                      .HasForeignKey(c => c.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // AllowanceType Configuration
            builder.Entity<AllowanceType>(entity =>
            {
                entity.HasKey(at => at.AllowanceTypeId);
                entity.HasIndex(at => at.Name);
                entity.HasIndex(at => at.ProjectId);

                entity.Property(at => at.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(at => at.Description)
                    .HasMaxLength(500);

                entity.Property(at => at.DefaultAmount)
                    .HasPrecision(18, 2);

                entity.Property(at => at.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(at => at.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(at => at.Project)
                      .WithMany(p => p.AllowanceTypes)
                      .HasForeignKey(at => at.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // AllowancePayment Configuration
            builder.Entity<AllowancePayment>(entity =>
            {
                entity.HasKey(ap => ap.PaymentId);
                entity.HasIndex(ap => ap.PersonId);
                entity.HasIndex(ap => ap.AllowanceTypeId);
                entity.HasIndex(ap => ap.ProjectId);
                entity.HasIndex(ap => ap.PaymentStatusId);

                entity.Property(ap => ap.Amount)
                    .HasPrecision(18, 2);

                entity.Property(ap => ap.RatePerAcre)
                    .HasPrecision(18, 2);

                entity.Property(ap => ap.TotalLandArea)
                    .HasPrecision(18, 2);

                entity.Property(ap => ap.Currency)
                    .HasMaxLength(10)
                    .HasDefaultValue("PKR");

                entity.Property(ap => ap.Remarks)
                    .HasMaxLength(500);

                entity.Property(ap => ap.TransactionReference)
                    .HasMaxLength(100);

                entity.Property(ap => ap.ChequeNumber)
                    .HasMaxLength(100);

                entity.Property(ap => ap.PaymentMethod)
                    .HasMaxLength(50);

                entity.Property(ap => ap.BankName)
                    .HasMaxLength(100);

                entity.Property(ap => ap.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(ap => ap.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(ap => ap.IsDeleted)
                    .HasDefaultValue(false);

                // Relationships
                entity.HasOne(ap => ap.Person)
                      .WithMany(p => p.AllowancePayments)
                      .HasForeignKey(ap => ap.PersonId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ap => ap.AllowanceType)
                      .WithMany(at => at.AllowancePayments)
                      .HasForeignKey(ap => ap.AllowanceTypeId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ap => ap.Project)
                      .WithMany()
                      .HasForeignKey(ap => ap.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ap => ap.PaymentStatus)
                      .WithMany()
                      .HasForeignKey(ap => ap.PaymentStatusId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // ProjectLandOwner Configuration
            builder.Entity<ProjectLandOwner>(entity =>
            {
                entity.HasKey(lo => lo.LandOwnerId);
                entity.HasIndex(lo => lo.ProjectId);
                entity.HasIndex(lo => lo.GovernmentId);

                entity.Property(lo => lo.FullName)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(lo => lo.ContactPhone)
                    .HasMaxLength(50);

                entity.Property(lo => lo.Address)
                    .HasMaxLength(250);

                entity.Property(lo => lo.GovernmentId)
                    .HasMaxLength(50);

                entity.Property(lo => lo.FatherName)
                    .HasMaxLength(150);

                entity.Property(lo => lo.LandArea)
                    .HasPrecision(18, 2);

                entity.Property(lo => lo.LandLocation)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(lo => lo.LandType)
                    .HasMaxLength(50)
                    .HasDefaultValue("Agricultural");

                entity.Property(lo => lo.LandValue)
                    .HasPrecision(18, 2);

                entity.Property(lo => lo.PaidAmount)
                    .HasPrecision(18, 2);

                entity.Property(lo => lo.RemainingAmount)
                    .HasPrecision(18, 2);

                entity.Property(lo => lo.Remarks)
                    .HasMaxLength(500);

                entity.Property(lo => lo.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(lo => lo.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(lo => lo.Project)
                      .WithMany(p => p.LandOwners)
                      .HasForeignKey(lo => lo.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(lo => lo.PaymentStatus)
                      .WithMany()
                      .HasForeignKey(lo => lo.PaymentStatusId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // ContactMessage Configuration
            builder.Entity<ContactMessage>(entity =>
            {
                entity.HasKey(cm => cm.Message);

                entity.Property(cm => cm.FirstName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(cm => cm.Email)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(cm => cm.Subject)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(cm => cm.Message)
                    .IsRequired();

                entity.Property(cm => cm.Status)
                    .HasMaxLength(20)
                    .HasDefaultValue("New");

                entity.Property(cm => cm.Priority)
                    .HasMaxLength(20)
                    .HasDefaultValue("Normal");

                entity.Property(cm => cm.SubmittedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // CustomField Configuration
            builder.Entity<CustomField>(entity =>
            {
                entity.HasKey(cf => cf.CustomFieldId);
                entity.HasIndex(cf => cf.FieldName);
                entity.HasIndex(cf => cf.IsActive);

                entity.Property(cf => cf.FieldName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(cf => cf.FieldType)
                    .HasMaxLength(20)
                    .HasDefaultValue("Text");

                entity.Property(cf => cf.DropdownOptions)
                    .HasMaxLength(500);

                entity.Property(cf => cf.IsActive)
                    .HasDefaultValue(true);

                entity.Property(cf => cf.DisplayOrder)
                    .HasDefaultValue(0);

                entity.Property(cf => cf.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // LandOwnerCustomValue Configuration
            builder.Entity<LandOwnerCustomValue>(entity =>
            {
                entity.HasKey(cv => cv.CustomValueId);
                entity.HasIndex(cv => cv.LandOwnerId);
                entity.HasIndex(cv => cv.CustomFieldId);

                entity.Property(cv => cv.FieldValue)
                    .HasMaxLength(500);

                entity.Property(cv => cv.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(cv => cv.UpdatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(cv => cv.LandOwner)
                    .WithMany(lo => lo.CustomValues)
                    .HasForeignKey(cv => cv.LandOwnerId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cv => cv.CustomField)
                    .WithMany()
                    .HasForeignKey(cv => cv.CustomFieldId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Voucher Configuration
            builder.Entity<Voucher>(entity =>
            {
                entity.HasKey(v => v.VoucherId);
                entity.HasIndex(v => v.VoucherNumber).IsUnique();
                entity.HasIndex(v => v.ProjectId);
                entity.HasIndex(v => v.CreatedAt);

                entity.Property(v => v.VoucherNumber)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(v => v.VoucherType)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue("Individual");

                entity.Property(v => v.Status)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue("Draft");

                entity.Property(v => v.TotalAmount)
                    .HasPrecision(18, 2);

                entity.Property(v => v.Remarks)
                    .HasMaxLength(500);

                entity.Property(v => v.CreatedBy)
                    .HasMaxLength(100);

                entity.Property(v => v.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(v => v.UpdatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relationships
                entity.HasOne(v => v.Project)
                      .WithMany(p => p.Vouchers)
                      .HasForeignKey(v => v.ProjectId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(v => v.AllowanceType)
                      .WithMany()
                      .HasForeignKey(v => v.AllowanceTypeId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure decimal precision for all decimal properties
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                    {
                        property.SetPrecision(18);
                        property.SetScale(2);
                    }
                }
            }
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Set CreatedAt for new entities
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is IAuditable && e.State == EntityState.Added);

            foreach (var entityEntry in entries)
            {
                if (entityEntry.Entity is IAuditable auditable)
                {
                    auditable.CreatedAt = DateTime.UtcNow;
                }
            }

            // Set UpdatedAt for modified entities
            var modifiedEntries = ChangeTracker.Entries()
                .Where(e => e.Entity is IAuditable && (e.State == EntityState.Modified || e.State == EntityState.Added));

            foreach (var entityEntry in modifiedEntries)
            {
                if (entityEntry.Entity is IAuditable auditable)
                {
                    auditable.UpdatedAt = DateTime.UtcNow;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }

    // Interface for entities that need audit tracking
    public interface IAuditable
    {
        DateTime CreatedAt { get; set; }
        DateTime? UpdatedAt { get; set; }
        string CreatedBy { get; set; }
    }
}