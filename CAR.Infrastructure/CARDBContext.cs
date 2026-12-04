using CAR.Domain.Entities;
using CAR.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CAR.Infrastructure;

public sealed class CarDbContext(
    DbContextOptions<CarDbContext> options)
    : IdentityDbContext<
        AppUser,
        AppRole,
        Guid,
        IdentityUserClaim<Guid>,
        AppUserRole,
        IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>,
        IdentityUserToken<Guid>>(options)
{
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarAudit> CarAudits => Set<CarAudit>();
    public DbSet<Plant> Plants => Set<Plant>();
    public DbSet<ProductionLine> ProductionLines => Set<ProductionLine>();
    public DbSet<CarSource> CarSources => Set<CarSource>();
    public DbSet<Severity> Severities => Set<Severity>();
    public DbSet<CarAttachment> CarAttachments => Set<CarAttachment>();
    public DbSet<NotificationOutbox> NotificationOutbox => Set<NotificationOutbox>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<ReminderDispatch> ReminderDispatches => Set<ReminderDispatch>();
    public DbSet<CarNumberCounter> CarNumberCounters => Set<CarNumberCounter>();
    public DbSet<SeedImportRun> SeedImportRuns => Set<SeedImportRun>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<AppUser>().Where(entry => entry.State == EntityState.Added))
        {
            if (string.IsNullOrWhiteSpace(entry.Entity.DisplayName))
            {
                entry.Entity.DisplayName = entry.Entity.Email ?? entry.Entity.UserName ?? "User";
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>().ToTable("AppUsers");
        modelBuilder.Entity<AppRole>().ToTable("AppRoles");
        modelBuilder.Entity<AppUserRole>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("AppUserClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("AppUserLogins");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("AppRoleClaims");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("AppUserTokens");

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.Property(user => user.DisplayName).HasMaxLength(150).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.UserName).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedUserName).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(user => user.CreatedUtc).HasColumnType("datetime2");
        });

        modelBuilder.Entity<AppRole>(entity =>
        {
            entity.Property(role => role.Name).HasMaxLength(80).IsRequired();
            entity.Property(role => role.NormalizedName).HasMaxLength(80).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();
            entity.HasData(
                new AppRole
                {
                    Id = Guid.Parse("00000000-0000-0000-0000-000000000101"),
                    Name = "Car.Initiator",
                    NormalizedName = "CAR.INITIATOR",
                    ConcurrencyStamp = "role-car-initiator"
                },
                new AppRole
                {
                    Id = Guid.Parse("00000000-0000-0000-0000-000000000102"),
                    Name = "Car.Owner",
                    NormalizedName = "CAR.OWNER",
                    ConcurrencyStamp = "role-car-owner"
                },
                new AppRole
                {
                    Id = Guid.Parse("00000000-0000-0000-0000-000000000103"),
                    Name = "Car.Approver",
                    NormalizedName = "CAR.APPROVER",
                    ConcurrencyStamp = "role-car-approver"
                },
                new AppRole
                {
                    Id = Guid.Parse("00000000-0000-0000-0000-000000000104"),
                    Name = "Administrator",
                    NormalizedName = "ADMINISTRATOR",
                    ConcurrencyStamp = "role-administrator"
                });
        });

        modelBuilder.Entity<AppUserRole>(entity =>
        {
            entity.Property(role => role.GrantedUtc).HasColumnType("datetime2");
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(role => role.GrantedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Plant>(entity =>
        {
            entity.ToTable("Plants");
            entity.HasKey(plant => plant.Id);
            entity.Property(plant => plant.Code).HasMaxLength(30).IsRequired();
            entity.Property(plant => plant.Name).HasMaxLength(150).IsRequired();
            entity.Property(plant => plant.TimeZoneId).HasMaxLength(100).IsRequired();
            entity.HasIndex(plant => plant.Code).IsUnique();
        });

        modelBuilder.Entity<ProductionLine>(entity =>
        {
            entity.ToTable("ProductionLines");
            entity.HasKey(line => line.Id);
            entity.Property(line => line.Code).HasMaxLength(30).IsRequired();
            entity.Property(line => line.Name).HasMaxLength(150).IsRequired();
            entity.HasIndex(line => new { line.PlantId, line.Code }).IsUnique();
            entity.HasOne<Plant>()
                .WithMany()
                .HasForeignKey(line => line.PlantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarSource>(entity =>
        {
            entity.ToTable("CarSources");
            entity.HasKey(source => source.Id);
            entity.Property(source => source.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(source => source.Name).IsUnique();
        });

        modelBuilder.Entity<Severity>(entity =>
        {
            entity.ToTable("Severities");
            entity.HasKey(severity => severity.Id);
            entity.Property(severity => severity.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(severity => severity.Name).IsUnique();
        });

        modelBuilder.Entity<Car>(entity =>
        {
            entity.ToTable("Cars");
            entity.HasKey(car => car.Id);
            entity.Property(car => car.CarNumber).HasMaxLength(32).IsRequired();
            entity.HasIndex(car => car.CarNumber).IsUnique();
            entity.Property(car => car.Title).HasMaxLength(200).IsRequired();
            entity.Property(car => car.Description).HasMaxLength(4000).IsRequired();
            entity.Property(car => car.PartNumber).HasMaxLength(100);
            entity.Property(car => car.DueDate).HasColumnType("date");
            entity.Property(car => car.Status).HasConversion<string>().HasMaxLength(40);
            entity.Property(car => car.ContainmentAction).HasColumnType("nvarchar(max)");
            entity.Property(car => car.RootCause).HasColumnType("nvarchar(max)");
            entity.Property(car => car.CorrectiveActionPlan).HasColumnType("nvarchar(max)");
            entity.Property(car => car.VerificationNotes).HasColumnType("nvarchar(max)");
            entity.Property(car => car.Version).IsRowVersion();
            entity.Property(car => car.CreatedUtc).HasColumnType("datetime2");
            entity.Property(car => car.ModifiedUtc).HasColumnType("datetime2");
            entity.HasIndex(car => car.Status);
            entity.HasIndex(car => car.SeverityId);
            entity.HasIndex(car => car.DueDate);
            entity.HasIndex(car => car.OwnerUserId);
            entity.HasIndex(car => car.ApproverUserId);
            entity.HasOne<CarSource>()
                .WithMany()
                .HasForeignKey(car => car.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Severity>()
                .WithMany()
                .HasForeignKey(car => car.SeverityId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Plant>()
                .WithMany()
                .HasForeignKey(car => car.PlantId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionLine>()
                .WithMany()
                .HasForeignKey(car => car.ProductionLineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(car => car.InitiatorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(car => car.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(car => car.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarAudit>(entity =>
        {
            entity.ToTable("CarAudits");
            entity.HasKey(audit => audit.Id);
            entity.Property(audit => audit.EventType).HasMaxLength(50).IsRequired();
            entity.Property(audit => audit.FromStatus).HasMaxLength(40);
            entity.Property(audit => audit.ToStatus).HasMaxLength(40);
            entity.Property(audit => audit.ChangeSummary).HasMaxLength(2000).IsRequired();
            entity.Property(audit => audit.CorrelationId).HasMaxLength(100);
            entity.Property(audit => audit.OccurredUtc).HasColumnType("datetime2");
            entity.HasIndex(audit => new { audit.CarId, audit.OccurredUtc });
            entity.HasOne<Car>()
                .WithMany()
                .HasForeignKey(audit => audit.CarId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(audit => audit.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarAttachment>(entity =>
        {
            entity.ToTable("CarAttachments");
            entity.HasKey(attachment => attachment.Id);
            entity.Property(attachment => attachment.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(attachment => attachment.StorageKey).HasMaxLength(100).IsRequired();
            entity.HasIndex(attachment => attachment.StorageKey).IsUnique();
            entity.Property(attachment => attachment.ContentType).HasMaxLength(150).IsRequired();
            entity.Property(attachment => attachment.Extension).HasMaxLength(12).IsRequired();
            entity.Property(attachment => attachment.UploadedUtc).HasColumnType("datetime2");
            entity.Property(attachment => attachment.DeletedUtc).HasColumnType("datetime2");
            entity.HasIndex(attachment => new { attachment.CarId, attachment.IsDeleted });
            entity.HasOne<Car>()
                .WithMany()
                .HasForeignKey(attachment => attachment.CarId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(attachment => attachment.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(attachment => attachment.DeletedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotificationOutbox>(entity =>
        {
            entity.ToTable("NotificationOutbox");
            entity.HasKey(outbox => outbox.Id);
            entity.Property(outbox => outbox.EventType).HasMaxLength(60).IsRequired();
            entity.Property(outbox => outbox.RecipientKey).HasMaxLength(256).IsRequired();
            entity.Property(outbox => outbox.Channel).HasMaxLength(20).IsRequired();
            entity.Property(outbox => outbox.DeduplicationKey).HasMaxLength(300).IsRequired();
            entity.HasIndex(outbox => outbox.DeduplicationKey).IsUnique();
            entity.Property(outbox => outbox.Payload).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(outbox => outbox.Status).HasMaxLength(20).IsRequired();
            entity.Property(outbox => outbox.CreatedUtc).HasColumnType("datetime2");
            entity.Property(outbox => outbox.NextAttemptUtc).HasColumnType("datetime2");
            entity.Property(outbox => outbox.SentUtc).HasColumnType("datetime2");
            entity.HasOne<Car>()
                .WithMany()
                .HasForeignKey(outbox => outbox.CarId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotificationDelivery>(entity =>
        {
            entity.ToTable("NotificationDeliveries");
            entity.HasKey(delivery => delivery.Id);
            entity.Property(delivery => delivery.ProviderReference).HasMaxLength(200);
            entity.Property(delivery => delivery.Result).HasMaxLength(30).IsRequired();
            entity.Property(delivery => delivery.ErrorSummary).HasMaxLength(1000);
            entity.Property(delivery => delivery.AttemptedUtc).HasColumnType("datetime2");
            entity.HasOne<NotificationOutbox>()
                .WithMany()
                .HasForeignKey(delivery => delivery.OutboxId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReminderDispatch>(entity =>
        {
            entity.ToTable("ReminderDispatches");
            entity.HasKey(dispatch => dispatch.Id);
            entity.Property(dispatch => dispatch.ReminderType).HasMaxLength(30).IsRequired();
            entity.Property(dispatch => dispatch.ReminderBusinessDate).HasColumnType("date");
            entity.Property(dispatch => dispatch.RecipientKey).HasMaxLength(256).IsRequired();
            entity.Property(dispatch => dispatch.Channel).HasMaxLength(20).IsRequired();
            entity.Property(dispatch => dispatch.DeduplicationKey).HasMaxLength(300).IsRequired();
            entity.HasIndex(dispatch => dispatch.DeduplicationKey).IsUnique();
            entity.Property(dispatch => dispatch.CreatedUtc).HasColumnType("datetime2");
            entity.HasOne<Car>()
                .WithMany()
                .HasForeignKey(dispatch => dispatch.CarId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarNumberCounter>(entity =>
        {
            entity.ToTable("CarNumberCounters");
            entity.HasKey(counter => counter.ScopeKey);
            entity.Property(counter => counter.ScopeKey).HasMaxLength(50);
            entity.Property(counter => counter.ModifiedUtc).HasColumnType("datetime2");
        });

        modelBuilder.Entity<SeedImportRun>(entity =>
        {
            entity.ToTable("SeedImportRuns");
            entity.HasKey(run => run.Id);
            entity.Property(run => run.SourceName).HasMaxLength(255).IsRequired();
            entity.Property(run => run.StartedUtc).HasColumnType("datetime2");
            entity.Property(run => run.CompletedUtc).HasColumnType("datetime2");
            entity.Property(run => run.Result).HasMaxLength(30).IsRequired();
        });
    }
}
