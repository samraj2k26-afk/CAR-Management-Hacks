using CAR.Application.Common.Abstractions;
using CAR.Domain.Cars;
using CAR.Domain.Numbering;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CAR.Infrastructure.Persistence;

public sealed class CarDbContext : DbContext, IApplicationDbContext
{
    public CarDbContext(DbContextOptions<CarDbContext> options)
        : base(options)
    {
    }

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarAuditEntry> CarAuditEntries => Set<CarAuditEntry>();
    public DbSet<CarNumberSequence> CarNumberSequences => Set<CarNumberSequence>();

    public override int SaveChanges()
    {
        ApplyConcurrencyTokens();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyConcurrencyTokens();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyConcurrencyTokens();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyConcurrencyTokens();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<UserRoleAssignment>(entity =>
        {
            entity.ToTable("UserRoleAssignments");
            entity.HasKey(x => new { x.UserId, x.Role });
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(50);
            entity.HasOne(x => x.User)
                .WithMany(x => x.RoleAssignments)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Car>(entity =>
        {
            entity.ToTable("Cars");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.Source).HasConversion<string>().HasMaxLength(50).IsRequired();
            entity.Property(x => x.Severity).HasConversion<string>().HasMaxLength(50).IsRequired();
            entity.Property(x => x.Plant).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Line).HasMaxLength(100);
            entity.Property(x => x.PartNumber).HasMaxLength(100);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(50).IsRequired();
            entity.Property(x => x.RowVersion).IsRequired().IsConcurrencyToken().ValueGeneratedNever();
            entity.HasIndex(x => x.Number).IsUnique();
            entity.HasOne(x => x.Initiator).WithMany().HasForeignKey(x => x.InitiatorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Approver).WithMany().HasForeignKey(x => x.ApproverId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CarAuditEntry>(entity =>
        {
            entity.ToTable("CarAuditEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ActionType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ChangedByUserId).HasMaxLength(100);
            entity.Property(x => x.FromStatus).HasMaxLength(50);
            entity.Property(x => x.ToStatus).HasMaxLength(50);
            entity.HasOne(x => x.Car)
                .WithMany(x => x.AuditEntries)
                .HasForeignKey(x => x.CarId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CarNumberSequence>(entity =>
        {
            entity.ToTable("CarNumberSequences");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RowVersion).IsRequired().IsConcurrencyToken().ValueGeneratedNever();
            entity.HasIndex(x => x.Year).IsUnique();
        });
    }

    private void ApplyConcurrencyTokens()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not EntityState.Added and not EntityState.Modified)
            {
                continue;
            }

            if (entry.Entity is Car or CarNumberSequence)
            {
                entry.Property(nameof(Car.RowVersion)).CurrentValue = CreateConcurrencyToken();
            }
        }
    }

    private static byte[] CreateConcurrencyToken()
    {
        return Guid.NewGuid().ToByteArray();
    }
}
