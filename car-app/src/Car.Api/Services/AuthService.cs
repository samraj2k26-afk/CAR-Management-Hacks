using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Car.Api.Data;
using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Car.Api.Services;

/// <summary>Local username/password sign-in (NFR-01). Roles come from the database, never from the client.</summary>
public sealed class AuthService(CarDb db, PlantClock clock, IConfiguration cfg)
{
    static readonly PasswordHasher<AppUser> Hasher = new();
    const int MaxFailures = 5;

    public async Task<LoginResponse> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        var name = (r.UserName ?? "").Trim();
        var user = await db.Users.Include(u => u.RoleAssignments).FirstOrDefaultAsync(u => u.UserName == name, ct);
        var invalid = new CarException(401, "Invalid user name or password.");
        if (user is null || !user.IsActive || user.PasswordHash is null)
        {
            Hasher.HashPassword(new AppUser(), r.Password ?? ""); // keep timing similar for unknown users
            throw invalid;
        }
        if (user.LockoutUntil is { } until && until > clock.UtcNow) throw new CarException(429, "Too many failed attempts. Try again in a few minutes.");

        var result = Hasher.VerifyHashedPassword(user, user.PasswordHash, r.Password ?? "");
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLogins++;
            if (user.FailedLogins >= MaxFailures) { user.LockoutUntil = clock.UtcNow.AddMinutes(5); user.FailedLogins = 0; }
            await db.SaveChangesAsync(ct);
            throw invalid;
        }
        user.FailedLogins = 0;
        user.LockoutUntil = null;
        await db.SaveChangesAsync(ct);
        return Issue(user);
    }

    LoginResponse Issue(AppUser u)
    {
        var expires = clock.UtcNow.AddMinutes(cfg.GetValue("Jwt:ExpiryMinutes", 60));
        var claims = new List<Claim> { new("sub", u.Id.ToString()), new("name", u.DisplayName) };
        claims.AddRange(u.RoleList.Where(r => Roles.All.Contains(r)).Select(r => new Claim("role", r)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
        var token = new JwtSecurityToken(cfg["Jwt:Issuer"], cfg["Jwt:Audience"], claims, notBefore: clock.UtcNow.UtcDateTime,
            expires: expires.UtcDateTime, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var me = new MeDto(u.Id, u.UserName, u.DisplayName, u.RoleList, Roles.Effective(u.RoleList).ToString());
        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, me);
    }

    public static string Hash(AppUser u, string password) => Hasher.HashPassword(u, password);
}
