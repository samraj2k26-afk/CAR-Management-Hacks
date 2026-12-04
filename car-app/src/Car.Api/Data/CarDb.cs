using Car.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Design;

namespace Car.Api.Data;

public class CarDb(DbContextOptions<CarDb> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<CarRecord> Cars => Set<CarRecord>();
    public DbSet<CarHistory> History => Set<CarHistory>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasSequence<long>("CarNumbers", "dbo").StartsAt(1).IncrementsBy(1);

        b.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.UserName).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.UserName).HasMaxLength(100);
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Ignore(x => x.RoleList);
        });

        b.Entity<UserRoleAssignment>(e =>
        {
            e.ToTable("UserRoleAssignments");
            e.HasKey(x => new { x.UserId, x.Role });
            e.Property(x => x.Role).HasMaxLength(50);
            e.HasOne(x => x.User).WithMany(x => x.RoleAssignments).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CarRecord>(e =>
        {
            e.ToTable("Cars");
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.DueDate);
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.Plant);
            e.Property(x => x.Number).HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Plant).HasMaxLength(200);
            e.Property(x => x.Line).HasMaxLength(100);
            e.Property(x => x.PartNumber).HasMaxLength(100);
            e.Property(x => x.ContainmentAction).HasMaxLength(4000);
            e.Property(x => x.RootCause).HasMaxLength(4000);
            e.Property(x => x.CorrectiveActionPlan).HasMaxLength(4000);
            e.Property(x => x.VerificationNotes).HasMaxLength(4000);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.Ignore(x => x.IsFinal);
        });

        b.Entity<CarHistory>(e =>
        {
            e.ToTable("CarHistory");
            e.HasIndex(x => new { x.CarId, x.At });
            e.Property(x => x.Kind).HasMaxLength(40);
            e.Property(x => x.Field).HasMaxLength(60);
            e.Property(x => x.OldValue).HasMaxLength(4000);
            e.Property(x => x.NewValue).HasMaxLength(4000);
            e.Property(x => x.FromStatus).HasMaxLength(30);
            e.Property(x => x.ToStatus).HasMaxLength(30);
            e.Property(x => x.Comment).HasMaxLength(2000);
            e.Property(x => x.UserName).HasMaxLength(200);
        });

        b.Entity<Attachment>(e =>
        {
            e.HasIndex(x => x.CarId);
            e.Property(x => x.FileName).HasMaxLength(260);
            e.Property(x => x.ContentType).HasMaxLength(120);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.StorageKey).HasMaxLength(100);
            e.Property(x => x.UploadedByName).HasMaxLength(200);
        });

        b.Entity<OutboxMessage>(e =>
        {
            e.HasIndex(x => x.DedupKey).IsUnique();
            e.HasIndex(x => new { x.SentAt, x.NextAttemptAt });
            e.Property(x => x.Channel).HasMaxLength(10);
            e.Property(x => x.Event).HasMaxLength(30);
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.Body).HasMaxLength(2000);
            e.Property(x => x.DedupKey).HasMaxLength(200);
            e.Property(x => x.LastError).HasMaxLength(500);
        });
    }

    // FR-21 / G4: the application can never update or delete history rows.
    static void GuardHistory(ChangeTracker t)
    {
        if (t.Entries<CarHistory>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("CarHistory is append-only.");
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardHistory(ChangeTracker);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardHistory(ChangeTracker);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}

/// <summary>Lets `dotnet ef migrations add Initial` run without starting the web host.</summary>
public class CarDbFactory : IDesignTimeDbContextFactory<CarDb>
{
    public CarDb CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Car")
                 ?? "Server=localhost;Database=CarDb;Trusted_Connection=True;TrustServerCertificate=True";
        return new CarDb(new DbContextOptionsBuilder<CarDb>().UseSqlServer(cs).Options);
    }
}
