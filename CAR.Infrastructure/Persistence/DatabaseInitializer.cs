using CAR.Application.Common.Abstractions;
using CAR.Application.Common.Constants;
using CAR.Domain.Numbering;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CAR.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly CarDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly BootstrapOptions _bootstrapOptions;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DatabaseInitializer(
        CarDbContext dbContext,
        IPasswordHasher passwordHasher,
        BootstrapOptions bootstrapOptions,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _bootstrapOptions = bootstrapOptions;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var configuredUser in _bootstrapOptions.Users)
        {
            if (string.IsNullOrWhiteSpace(configuredUser.Email))
            {
                throw new InvalidOperationException("Bootstrap user email is required.");
            }

            if (string.IsNullOrWhiteSpace(configuredUser.DisplayName))
            {
                throw new InvalidOperationException($"Bootstrap display name is required for '{configuredUser.Email}'.");
            }

            if (string.IsNullOrWhiteSpace(configuredUser.Password))
            {
                throw new InvalidOperationException($"Bootstrap password is required for '{configuredUser.Email}'.");
            }

            if (configuredUser.Roles.Count == 0)
            {
                throw new InvalidOperationException($"At least one bootstrap role is required for '{configuredUser.Email}'.");
            }

            var normalizedEmail = configuredUser.Email.Trim().ToUpperInvariant();
            var exists = await _dbContext.Users.AnyAsync(x => x.Email.ToUpper() == normalizedEmail, cancellationToken);
            if (exists)
            {
                continue;
            }

            var roles = configuredUser.Roles
                .Select(roleName =>
                {
                    if (!RoleNames.TryParse(roleName, out var role))
                    {
                        throw new InvalidOperationException($"Unknown bootstrap role '{roleName}' for '{configuredUser.Email}'.");
                    }

                    return role;
                })
                .Distinct()
                .ToArray();

            var user = new ApplicationUser(
                configuredUser.Email,
                configuredUser.DisplayName,
                _passwordHasher.HashPassword(configuredUser.Password));
            user.ReplaceRoles(roles);
            _dbContext.Users.Add(user);
        }

        var currentYear = _dateTimeProvider.UtcNow.Year;
        if (!await _dbContext.CarNumberSequences.AnyAsync(x => x.Year == currentYear, cancellationToken))
        {
            _dbContext.CarNumberSequences.Add(new CarNumberSequence(currentYear, 0));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
