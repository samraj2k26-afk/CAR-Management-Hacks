using CAR.Application.Administration.Dtos;
using CAR.Application.Common.Abstractions;
using CAR.Application.Common.Constants;
using CAR.Application.Common.Exceptions;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CAR.Application.Administration.Services;

public sealed class AdminUserService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher _passwordHasher;

    public AdminUserService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyCollection<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken)
    {
        EnsureAdminAccess();

        var users = await _dbContext.Users
            .AsNoTracking()
            .Include(x => x.RoleAssignments)
            .OrderBy(x => x.DisplayName)
            .ToListAsync(cancellationToken);

        return users.Select(Map).ToArray();
    }

    public async Task<AdminUserSummaryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        EnsureAdminAccess();

        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User was not found.");
        }

        return Map(user);
    }

    public async Task<AdminUserSummaryDto> CreateUserAsync(CreateAdminUserRequest request, CancellationToken cancellationToken)
    {
        EnsureAdminAccess();
        ValidateCreateRequest(request);

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var exists = await _dbContext.Users.AnyAsync(x => x.Email.ToUpper() == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["email"] = ["A user with this email already exists."],
            });
        }

        var roles = ParseRoles(request.Roles, "roles");
        var user = new ApplicationUser(
            request.Email.Trim(),
            request.DisplayName.Trim(),
            _passwordHasher.HashPassword(request.Password));
        user.ReplaceRoles(roles);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(user.Id, cancellationToken);
    }

    public async Task<AdminUserSummaryDto> UpdateRolesAsync(Guid id, UpdateUserRolesRequest request, CancellationToken cancellationToken)
    {
        EnsureAdminAccess();

        var user = await _dbContext.Users
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User was not found.");
        }

        var roles = ParseRoles(request.Roles, "roles");
        user.ReplaceRoles(roles);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    public async Task<AdminUserSummaryDto> UpdateStatusAsync(Guid id, UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        EnsureAdminAccess();

        var user = await _dbContext.Users
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User was not found.");
        }

        if (!request.IsActive && user.Id == _currentUser.UserId)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["isActive"] = ["You cannot deactivate your own account."],
            });
        }

        user.SetActive(request.IsActive);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    private void EnsureAdminAccess()
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        if (!_currentUser.HasRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Admin access is required.");
        }
    }

    private static void ValidateCreateRequest(CreateAdminUserRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errors["email"] = ["Email is required."];
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            errors["displayName"] = ["Display name is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errors["password"] = ["Password is required."];
        }
        else if (request.Password.Trim().Length < 8)
        {
            errors["password"] = ["Password must be at least 8 characters long."];
        }

        if (request.Roles.Count == 0)
        {
            errors["roles"] = ["At least one role is required."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static CarRole[] ParseRoles(IReadOnlyCollection<string> roleNames, string fieldName)
    {
        if (roleNames.Count == 0)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [fieldName] = ["At least one role is required."],
            });
        }

        var invalidRoles = roleNames
            .Where(roleName => !RoleNames.TryParse(roleName, out _))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (invalidRoles.Length > 0)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [fieldName] = [$"Invalid role values: {string.Join(", ", invalidRoles)}."],
            });
        }

        return roleNames.Select(roleName =>
        {
            RoleNames.TryParse(roleName, out var role);
            return role;
        }).Distinct().ToArray();
    }

    private static AdminUserSummaryDto Map(ApplicationUser user)
    {
        return new AdminUserSummaryDto
        {
            Id = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            IsActive = user.IsActive,
            Roles = user.RoleAssignments.Select(x => RoleNames.ToRoleName(x.Role)).OrderBy(x => x).ToArray(),
        };
    }
}
