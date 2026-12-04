namespace CAR.Domain.Entities;

public enum CarStatus
{
    Draft,
    Open,
    Containment,
    RootCauseAnalysis,
    CorrectiveAction,
    Verification,
    Closed,
    Cancelled
}

public sealed class Car
{
    public Guid Id { get; set; }
    public string CarNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int SourceId { get; set; }
    public int SeverityId { get; set; }
    public Guid PlantId { get; set; }
    public Guid? ProductionLineId { get; set; }
    public string? PartNumber { get; set; }
    public DateOnly? DueDate { get; set; }
    public Guid InitiatorUserId { get; set; }
    public Guid? OwnerUserId { get; set; }
    public Guid? ApproverUserId { get; set; }
    public CarStatus Status { get; set; }
    public string? ContainmentAction { get; set; }
    public string? RootCause { get; set; }
    public string? CorrectiveActionPlan { get; set; }
    public string? VerificationNotes { get; set; }
    public byte[] Version { get; set; } = [];
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
}
