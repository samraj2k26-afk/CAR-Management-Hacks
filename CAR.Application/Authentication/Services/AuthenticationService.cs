using CAR.Application.Authentication.Dtos;
using CAR.Application.Common.Abstractions;
using CAR.Application.Common.Constants;
using CAR.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CAR.Application.Authentication.Services;

public sealed class AuthenticationService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthenticationService(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["email"] = ["Email is required."],
                ["password"] = ["Password is required."],
            });
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Email.ToUpper() == normalizedEmail && x.IsActive, cancellationToken);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new ForbiddenException("Invalid email or password.");
        }

        var roles = user.RoleAssignments
            .Select(x => x.Role switch
            {
                Domain.Users.CarRole.Initiator => RoleNames.Initiator,
                Domain.Users.CarRole.Owner => RoleNames.Owner,
                Domain.Users.CarRole.Approver => RoleNames.Approver,
                _ => string.Empty,
            })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (roles.Length == 0)
        {
            throw new ForbiddenException("The signed-in user has no CAR role assignment.");
        }

        return new LoginResponse
        {
            AccessToken = _tokenService.CreateToken(user.Id, user.Email, roles),
            User = new UserProfileDto
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                Roles = roles,
            },
        };
    }
}
