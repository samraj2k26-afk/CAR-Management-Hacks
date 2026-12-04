using CAR.Domain.Cars;
using CAR.Domain.Numbering;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CAR.Application.Common.Abstractions;

public interface IApplicationDbContext
{
    DbSet<ApplicationUser> Users { get; }
    DbSet<UserRoleAssignment> UserRoleAssignments { get; }
    DbSet<Car> Cars { get; }
    DbSet<CarAuditEntry> CarAuditEntries { get; }
    DbSet<CarNumberSequence> CarNumberSequences { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
