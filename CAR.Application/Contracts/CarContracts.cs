using CAR.Domain.Entities;

namespace CAR.Application.Contracts;

public sealed record CarListQuery(
    string? Status,
    int? SeverityId,
    Guid? PlantId,
    Guid? OwnerUserId,
    bool? Overdue,
    string? Search,
    string? SortBy,
    bool Descending,
    int Page,
    int PageSize);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CarListItem(
    Guid Id,
    string CarNumber,
    string Title,
    int SeverityId,
    Guid PlantId,
    Guid? OwnerUserId,
    DateOnly? DueDate,
    CarStatus Status,
    byte[] Version);

public sealed record CarDetails(
    Guid Id,
    string CarNumber,
    string Title,
    string Description,
    int SourceId,
    int SeverityId,
    Guid PlantId,
    Guid? ProductionLineId,
    string? PartNumber,
    DateOnly? DueDate,
    Guid InitiatorUserId,
    Guid? OwnerUserId,
    Guid? ApproverUserId,
    CarStatus Status,
    string? ContainmentAction,
    string? RootCause,
    string? CorrectiveActionPlan,
    string? VerificationNotes,
    DateTime CreatedUtc,
    DateTime ModifiedUtc,
    byte[] Version);

public sealed record CreateCarRequest(
    string Title,
    string Description,
    int SourceId,
    int SeverityId,
    Guid PlantId,
    Guid? ProductionLineId,
    string? PartNumber);

public sealed record UpdateCarRequest(
    string Title,
    string Description,
    int SourceId,
    int SeverityId,
    Guid PlantId,
    Guid? ProductionLineId,
    string? PartNumber,
    string Version);

public sealed record TransitionCarRequest(
    CarStatus TargetStatus,
    string Version,
    Guid? OwnerUserId,
    Guid? ApproverUserId,
    DateOnly? DueDate,
    string? ContainmentAction,
    string? RootCause,
    string? CorrectiveActionPlan,
    string? VerificationNotes,
    string? Comment);

public sealed record ReassignOwnerRequest(Guid OwnerUserId, string Version);

public sealed record CarAuditItem(
    Guid Id,
    Guid? ActorUserId,
    string EventType,
    string? FromStatus,
    string? ToStatus,
    string ChangeSummary,
    DateTime OccurredUtc);

public sealed record DashboardSummary(
    IReadOnlyDictionary<string, int> ByStatus,
    IReadOnlyDictionary<string, int> BySeverity,
    int OverdueCount);

public sealed record ReferenceItem(
    string Id,
    string? Code,
    string Name,
    bool IsActive,
    string? TimeZoneId,
    int? SortOrder);

public sealed record ReferenceData(
    IReadOnlyList<ReferenceItem> Plants,
    IReadOnlyList<ReferenceItem> ProductionLines,
    IReadOnlyList<ReferenceItem> Sources,
    IReadOnlyList<ReferenceItem> Severities);
