namespace Car.Domain;

public enum CarStatus { Draft, Open, Containment, RootCauseAnalysis, CorrectiveAction, Verification, Closed, Cancelled }
public enum Severity { Low, Medium, High, Critical }
public enum CarSource { InternalAudit, CustomerComplaint, ProductionNonconformance, Supplier }
public enum CarRole { None = 0, Initiator = 1, Owner = 2, Approver = 3 }
public enum CarAction { Open, StartContainment, ToRootCause, ToCorrectiveAction, ToVerification, Close, Reject, Cancel }

public static class Roles
{
    public const string Initiator = "Car.Initiator";
    public const string Owner = "Car.Owner";
    public const string Approver = "Car.Approver";
    public static readonly string[] All = [Initiator, Owner, Approver];

    /// <summary>Each role includes the one before it, so the effective role is the highest one held.</summary>
    public static CarRole Effective(IEnumerable<string> roles)
    {
        var best = CarRole.None;
        foreach (var r in roles)
        {
            var c = r switch { Initiator => CarRole.Initiator, Owner => CarRole.Owner, Approver => CarRole.Approver, _ => CarRole.None };
            if (c > best) best = c;
        }
        return best;
    }
}

public sealed record Actor(Guid Id, CarRole Role);

/// <summary>Plain entity. No framework dependencies so workflow rules stay unit-testable.</summary>
public class CarRecord
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public CarSource Source { get; set; }
    public Severity Severity { get; set; }
    public string Plant { get; set; } = "";
    public string? Line { get; set; }
    public string? PartNumber { get; set; }
    public Guid InitiatorId { get; set; }
    public Guid? OwnerId { get; set; }
    public Guid? ApproverId { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? ContainmentAction { get; set; }
    public string? RootCause { get; set; }
    public string? CorrectiveActionPlan { get; set; }
    public string? VerificationNotes { get; set; }
    public CarStatus Status { get; set; } = CarStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public bool IsFinal => Status is CarStatus.Closed or CarStatus.Cancelled;
    public bool IsOverdue(DateOnly today) => DueDate is { } d && d < today && !IsFinal;
}

public static class Fields
{
    public const string Title = nameof(CarRecord.Title), Description = nameof(CarRecord.Description),
        Source = nameof(CarRecord.Source), Severity = nameof(CarRecord.Severity), Plant = nameof(CarRecord.Plant),
        Line = nameof(CarRecord.Line), PartNumber = nameof(CarRecord.PartNumber), Owner = "Owner", Approver = "Approver",
        DueDate = nameof(CarRecord.DueDate), Containment = nameof(CarRecord.ContainmentAction),
        RootCause = nameof(CarRecord.RootCause), CorrectiveAction = nameof(CarRecord.CorrectiveActionPlan),
        VerificationNotes = nameof(CarRecord.VerificationNotes);
}
