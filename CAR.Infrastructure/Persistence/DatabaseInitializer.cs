using CAR.Application.Common.Abstractions;
using CAR.Domain.Numbering;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CAR.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly CarDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public DatabaseInitializer(CarDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (!await _dbContext.Users.AnyAsync(cancellationToken))
        {
            var initiator = new ApplicationUser("initiator@car.local", "Ivy Initiator", _passwordHasher.HashPassword("Pass@word1"));
            initiator.RoleAssignments.Add(new UserRoleAssignment(initiator.Id, CarRole.Initiator));

            var owner = new ApplicationUser("owner@car.local", "Oscar Owner", _passwordHasher.HashPassword("Pass@word1"));
            owner.RoleAssignments.Add(new UserRoleAssignment(owner.Id, CarRole.Initiator));
            owner.RoleAssignments.Add(new UserRoleAssignment(owner.Id, CarRole.Owner));

            var approver = new ApplicationUser("approver@car.local", "Avery Approver", _passwordHasher.HashPassword("Pass@word1"));
            approver.RoleAssignments.Add(new UserRoleAssignment(approver.Id, CarRole.Initiator));
            approver.RoleAssignments.Add(new UserRoleAssignment(approver.Id, CarRole.Owner));
            approver.RoleAssignments.Add(new UserRoleAssignment(approver.Id, CarRole.Approver));

            _dbContext.Users.AddRange(initiator, owner, approver);
        }

        var currentYear = DateTime.UtcNow.Year;
        if (!await _dbContext.CarNumberSequences.AnyAsync(x => x.Year == currentYear, cancellationToken))
        {
            _dbContext.CarNumberSequences.Add(new CarNumberSequence(currentYear, 0));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
