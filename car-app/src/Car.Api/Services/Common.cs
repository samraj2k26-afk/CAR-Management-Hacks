using System.Security.Claims;
using Car.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Car.Api.Services;

public sealed class CarException(int status, string message, IDictionary<string, string[]>? errors = null) : Exception(message)
{
    public int Status { get; } = status;
    public IDictionary<string, string[]>? Errors { get; } = errors;
    public static CarException NotFound(string what = "CAR") => new(404, $"{what} not found.");
    public static CarException Forbidden(string msg = "You are not allowed to do this.") => new(403, msg);
    public static CarException Conflict(string msg) => new(409, msg);
    public static CarException Invalid(string field, string msg) =>
        new(400, msg, new Dictionary<string, string[]> { [field] = [msg] });
    public static CarException Reload() => new(409, "This CAR changed since you opened it. Reload it and try again.");
}

/// <summary>RFC 9457 problem details. Never leaks exception details for unexpected errors.</summary>
public sealed class CarExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is not CarException ce) return false;
        ctx.Response.StatusCode = ce.Status;
        var pd = new ProblemDetails { Status = ce.Status, Title = ce.Message, Detail = ce.Message };
        if (ce.Errors is not null) pd.Extensions["errors"] = ce.Errors;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = ctx, ProblemDetails = pd, Exception = null });
    }
}

public sealed record Caller(Guid Id, string Name, CarRole Role)
{
    public Actor Actor => new(Id, Role);

    public static Caller From(ClaimsPrincipal p)
    {
        var sub = p.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var id)) throw CarException.Forbidden("Invalid session.");
        return new Caller(id, p.FindFirstValue("name") ?? "unknown", Roles.Effective(p.FindAll("role").Select(c => c.Value)));
    }
}

public sealed class PlantOptions
{
    public string TimeZone { get; set; } = "UTC";
    public int ReminderHour { get; set; } = 7;
}

/// <summary>Plant-local "today" derived from the injectable clock (due dates are plant-local, timestamps UTC).</summary>
public sealed class PlantClock(TimeProvider clock, Microsoft.Extensions.Options.IOptions<PlantOptions> opt)
{
    readonly TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(opt.Value.TimeZone);
    public DateTimeOffset UtcNow => clock.GetUtcNow();
    public DateTimeOffset LocalNow => TimeZoneInfo.ConvertTime(UtcNow, tz);
    public DateOnly Today => DateOnly.FromDateTime(LocalNow.DateTime);
    public int ReminderHour => opt.Value.ReminderHour;
}

// ---------- DTOs ----------
public record LoginRequest(string UserName, string Password);
public record PersonDto(Guid Id, string DisplayName, string[] Roles);
public record MeDto(Guid Id, string UserName, string DisplayName, string[] Roles, string EffectiveRole);
public record LoginResponse(string Token, DateTimeOffset ExpiresAt, MeDto User);

public record CreateCarRequest(string? Title, string? Description, CarSource? Source, Severity? Severity, string? Plant,
    string? Line, string? PartNumber, Guid? OwnerId, Guid? ApproverId, DateOnly? DueDate);

/// <summary>Null means "not supplied". For optional text, empty string clears the value.</summary>
public record UpdateCarRequest(string? Title, string? Description, CarSource? Source, Severity? Severity, string? Plant,
    string? Line, string? PartNumber, Guid? OwnerId, Guid? ApproverId, DateOnly? DueDate,
    string? ContainmentAction, string? RootCause, string? CorrectiveActionPlan, string? VerificationNotes, string RowVersion);

public record TransitionRequest(CarAction Action, string? Comment, string RowVersion);
public record ReassignRequest(Guid OwnerId, string RowVersion);
public record CommentRequest(string Comment);

public record CarListItem(Guid Id, string Number, string Title, CarStatus Status, Severity Severity, string Plant,
    string? OwnerName, DateOnly? DueDate, DateTimeOffset CreatedAt, bool IsOverdue);
public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record ActionInfo(CarAction Action, bool RequiresComment, string[] Missing);
public record HistoryDto(Guid Id, DateTimeOffset At, string UserName, string Kind, string? Field, string? OldValue, string? NewValue,
    string? FromStatus, string? ToStatus, string? Comment);
public record AttachmentDto(Guid Id, string FileName, long SizeBytes, string ContentType, string UploadedByName, DateTimeOffset UploadedAt, bool CanRemove);

public record CarDetailDto(Guid Id, string Number, string Title, string Description, CarSource Source, Severity Severity, string Plant,
    string? Line, string? PartNumber, CarStatus Status, string InitiatorName, Guid? OwnerId, string? OwnerName, Guid? ApproverId,
    string? ApproverName, DateOnly? DueDate, string? ContainmentAction, string? RootCause, string? CorrectiveActionPlan,
    string? VerificationNotes, DateTimeOffset CreatedAt, DateTimeOffset? ClosedAt, bool IsOverdue, string RowVersion,
    ActionInfo[] AllowedActions, string[] EditableFields, bool CanAddAttachment, bool CanComment, bool CanReassign,
    IReadOnlyList<HistoryDto> History, IReadOnlyList<AttachmentDto> Attachments);

public record DashboardDto(int Total, int Open, int Overdue, Dictionary<string, int> ByStatus, Dictionary<string, int> BySeverity);
