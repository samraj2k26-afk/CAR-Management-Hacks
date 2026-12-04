using System.Diagnostics;
using System.Security.Claims;
using CAR.Application.Interfaces;

namespace CAR.Api.Authentication;

public sealed class HttpCurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
{
    private ClaimsPrincipal Principal =>
        httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("The current HTTP user is unavailable.");

    public Guid UserId
    {
        get
        {
            var value = Principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var userId)
                ? userId
                : throw new InvalidOperationException("The authenticated user ID is invalid.");
        }
    }

    public string? CorrelationId =>
        Activity.Current?.TraceId.ToString() ??
        httpContextAccessor.HttpContext?.TraceIdentifier;

    public bool IsInRole(string role) => Principal.IsInRole(role);
}
